using Bladesmith2048.scripts.console;
using Bladesmith2048.scripts.console.handlers;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.framework.config;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Environment;
using GFramework.Core.Systems;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.scripts.system.console;

/// <summary>
///     控制台命令系统：从 YAML 读取命令描述，绑定 C# handler，并提供补全与执行入口。
/// </summary>
public sealed class ConsoleCommandSystem : AbstractSystem, IConsoleCommandService
{
    private readonly List<ConsoleCommandDescriptor> _commands = [];
    private readonly List<Route> _routes = [];
    private readonly Dictionary<string, ConsoleCommandHandler> _handlers = new(StringComparer.Ordinal);
    private readonly ConsoleCommandParser _parser = new();
    private ConsoleCommandMatcher _matcher = new([]);

    private IArchitectureContext Architecture =>
        Context ?? throw new InvalidOperationException("ConsoleCommandSystem context is not initialized yet");

    /// <inheritdoc />
    public IReadOnlyList<ConsoleCommandDescriptor> Commands => _commands;

    /// <inheritdoc />
    protected override void OnInit()
    {
        RegisterHandlers();
        LoadCommands();
        _matcher = new ConsoleCommandMatcher(_commands, _parser);
    }

    /// <inheritdoc />
    public IReadOnlyList<ConsoleSuggestion> Suggest(string input, int caret) =>
        _matcher.Suggest(input, caret, (descriptor, args, prefix) =>
            _handlers.TryGetValue(descriptor.Handler, out var handler)
                ? handler.SuggestArguments(Architecture, args, prefix)
                : []);

    /// <inheritdoc />
    public async ValueTask<ConsoleCommandResult> ExecuteAsync(string input, IConsoleOutput output)
    {
        var tokens = _parser.Tokenize(input);
        if (tokens.Count == 0)
            return ConsoleCommandResult.Ok();

        var route = FindRoute(tokens);
        if (route is null)
        {
            var unknown = $"未知命令: {tokens[0].Text}";
            output.WriteError(unknown);
            return ConsoleCommandResult.Fail(unknown);
        }

        if (!_handlers.TryGetValue(route.Command.Handler, out var handler))
        {
            var missing = $"命令 {route.Command.Name} 没有对应 handler: {route.Command.Handler}";
            output.WriteError(missing);
            return ConsoleCommandResult.Fail(missing);
        }

        var args = tokens
            .Skip(route.Path.Count)
            .Select(static token => token.Text)
            .ToArray();
        var context = new ConsoleCommandContext(this, Architecture, output);

        try
        {
            var result = await handler.ExecuteAsync(context, args);
            if (!string.IsNullOrEmpty(result.Message))
            {
                if (result.Success)
                    output.WriteLine(result.Message);
                else
                    output.WriteError(result.Message);
            }

            return result;
        }
        catch (Exception exception)
        {
            var message = $"{route.Command.Name} 执行失败: {exception.Message}";
            output.WriteError(message);
            return ConsoleCommandResult.Fail(message);
        }
    }

    private void RegisterHandlers()
    {
        _handlers.Clear();
        foreach (var (id, handler) in ConsoleCommandHandlerCatalog.Create())
            _handlers[id] = handler;
    }

    private void LoadCommands()
    {
        _commands.Clear();
        _routes.Clear();

        var environment = Architecture.GetService<IEnvironment>();
        var isDevelopment = environment is null ||
                            string.Equals(environment.Name, GameConstants.Development, StringComparison.Ordinal);

        var table = Architecture.GetUtility<ConfigRuntime>().Registry.GetConsoleCommandTable();
        foreach (var entry in table.All())
        {
            var devOnly = entry.DevOnly ?? true;
            if (devOnly && !isDevelopment)
                continue;

            if (!_handlers.ContainsKey(entry.Handler))
                throw new InvalidOperationException(
                    $"Console command {entry.Id} references an unknown handler: {entry.Handler}");

            var path = SplitPath(entry.Name);
            if (path.Count == 0)
                throw new InvalidOperationException($"Console command {entry.Id} has an empty name");

            var aliases = SplitAliases(entry.Aliases);

            if (_commands.Any(command => string.Equals(command.Name, entry.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Duplicate console command name: {entry.Name}");

            var descriptor = new ConsoleCommandDescriptor(
                entry.Id,
                entry.Name,
                path,
                aliases,
                entry.Description,
                string.IsNullOrWhiteSpace(entry.Usage) ? entry.Name : entry.Usage,
                string.IsNullOrWhiteSpace(entry.Category) ? "general" : entry.Category,
                entry.Handler,
                devOnly,
                entry.Order ?? 0,
                entry.Hidden ?? false);

            _commands.Add(descriptor);
            AddRoute(descriptor.Path, descriptor);

            foreach (var alias in descriptor.Aliases)
            {
                var aliasPath = SplitPath(alias);
                if (aliasPath.Count > 0)
                    AddRoute(aliasPath, descriptor);
            }
        }
    }

    private void AddRoute(IReadOnlyList<string> path, ConsoleCommandDescriptor command)
    {
        if (_routes.Any(route => PathEquals(route.Path, path)))
            return;

        _routes.Add(new Route(path.ToArray(), command));
    }

    private Route? FindRoute(IReadOnlyList<ConsoleToken> tokens)
    {
        Route? best = null;
        foreach (var route in _routes)
        {
            if (route.Path.Count > tokens.Count)
                continue;

            var matched = true;
            for (var index = 0; index < route.Path.Count; index++)
            {
                if (!string.Equals(route.Path[index], tokens[index].Text, StringComparison.OrdinalIgnoreCase))
                {
                    matched = false;
                    break;
                }
            }

            if (matched && (best is null || route.Path.Count > best.Path.Count))
                best = route;
        }

        return best;
    }

    private static IReadOnlyList<string> SplitPath(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static IReadOnlyList<string> SplitAliases(string? aliases) =>
        string.IsNullOrWhiteSpace(aliases)
            ? []
            : aliases.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool PathEquals(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
            return false;

        for (var index = 0; index < left.Count; index++)
            if (!string.Equals(left[index], right[index], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    private sealed record Route(IReadOnlyList<string> Path, ConsoleCommandDescriptor Command);
}
