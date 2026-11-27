namespace Bladesmith2048.scripts.console;

/// <summary>
///     命令补全匹配器：负责命令路径补全，并把参数补全委托给 handler。
/// </summary>
public sealed class ConsoleCommandMatcher
{
    private readonly ConsoleCommandParser _parser;
    private readonly List<Route> _routes = [];

    /// <summary>根据命令描述构建匹配器。</summary>
    public ConsoleCommandMatcher(
        IReadOnlyList<ConsoleCommandDescriptor> commands,
        ConsoleCommandParser? parser = null)
    {
        _parser = parser ?? new ConsoleCommandParser();

        foreach (var command in commands)
        {
            if (command.Path.Count == 0)
                continue;

            AddRoute(command.Path, command);

            foreach (var alias in command.Aliases)
            {
                var path = Split(alias);
                if (path.Count > 0)
                    AddRoute(path, command);
            }
        }
    }

    /// <summary>
    ///     计算当前输入的补全候选。
    /// </summary>
    /// <param name="input">完整输入。</param>
    /// <param name="caret">光标位置。</param>
    /// <param name="argumentSuggestions">参数补全委托：命令、已完成的参数、当前参数前缀。</param>
    public IReadOnlyList<ConsoleSuggestion> Suggest(
        string input,
        int caret,
        Func<ConsoleCommandDescriptor, IReadOnlyList<string>, string, IReadOnlyList<string>> argumentSuggestions)
    {
        caret = Math.Clamp(caret, 0, input.Length);
        var tokens = _parser.Tokenize(input[..caret]);
        var endsWithSpace = caret > 0 && char.IsWhiteSpace(input[caret - 1]);

        var completeCount = endsWithSpace ? tokens.Count : Math.Max(0, tokens.Count - 1);
        var complete = new List<string>(completeCount);
        for (var index = 0; index < completeCount; index++)
            complete.Add(tokens[index].Text);

        var partial = endsWithSpace || tokens.Count == 0 ? string.Empty : tokens[^1].Text;
        var replaceStart = endsWithSpace || tokens.Count == 0 ? caret : tokens[^1].Start;
        var replaceLength = endsWithSpace || tokens.Count == 0 ? 0 : tokens[^1].Length;

        var pathSuggestions = BuildPathSuggestions(complete, partial, caret);
        if (pathSuggestions.Count > 0)
            return pathSuggestions;

        return BuildArgumentSuggestions(
            complete,
            partial,
            replaceStart,
            replaceLength,
            argumentSuggestions);
    }

    private IReadOnlyList<ConsoleSuggestion> BuildPathSuggestions(
        IReadOnlyList<string> complete,
        string partial,
        int caret)
    {
        return _routes
            .Where(route => complete.Count < route.Path.Count &&
                            StartsWith(route.Path, complete) &&
                            route.Path[complete.Count].StartsWith(partial, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static route => route.Command.Order)
            .ThenBy(static route => route.Command.Name, StringComparer.OrdinalIgnoreCase)
            .Select(route => new ConsoleSuggestion(
                route.Command.Usage.Length > 0 ? route.Command.Usage : route.Command.Name,
                route.Command.Name + " ",
                route.Command.Description,
                0,
                caret,
                ConsoleSuggestionKind.Command))
            .DistinctBy(static suggestion => suggestion.InsertText, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private IReadOnlyList<ConsoleSuggestion> BuildArgumentSuggestions(
        IReadOnlyList<string> complete,
        string partial,
        int replaceStart,
        int replaceLength,
        Func<ConsoleCommandDescriptor, IReadOnlyList<string>, string, IReadOnlyList<string>> argumentSuggestions)
    {
        Route? best = null;
        foreach (var route in _routes)
        {
            if (route.Path.Count > complete.Count)
                continue;

            if (!StartsWith(complete, route.Path))
                continue;

            if (best is null || route.Path.Count > best.Path.Count)
                best = route;
        }

        if (best is null)
            return [];

        var completedArgs = complete.Skip(best.Path.Count).ToList();
        var values = argumentSuggestions(best.Command, completedArgs, partial);
        if (values.Count == 0)
            return [];

        var prefix = completedArgs.Count > 0
            ? $"{best.Command.Name} {string.Join(' ', completedArgs)} "
            : $"{best.Command.Name} ";

        return values
            .Where(value => value.StartsWith(partial, StringComparison.OrdinalIgnoreCase))
            .Select(value => new ConsoleSuggestion(
                $"{prefix}{value}".TrimEnd(),
                value,
                best.Command.Description,
                replaceStart,
                replaceLength,
                ConsoleSuggestionKind.Argument))
            .DistinctBy(static suggestion => suggestion.InsertText, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private void AddRoute(IReadOnlyList<string> path, ConsoleCommandDescriptor command)
    {
        if (_routes.Any(route => PathEquals(route.Path, path)))
            return;

        _routes.Add(new Route(path.ToArray(), command));
    }

    private static bool StartsWith(IReadOnlyList<string> values, IReadOnlyList<string> prefix)
    {
        if (prefix.Count > values.Count)
            return false;

        for (var index = 0; index < prefix.Count; index++)
            if (!string.Equals(values[index], prefix[index], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    private static bool PathEquals(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
            return false;

        for (var index = 0; index < left.Count; index++)
            if (!string.Equals(left[index], right[index], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    private static IReadOnlyList<string> Split(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private sealed record Route(IReadOnlyList<string> Path, ConsoleCommandDescriptor Command);
}
