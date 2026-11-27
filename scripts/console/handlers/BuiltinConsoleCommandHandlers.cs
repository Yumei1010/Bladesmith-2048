// 内置命令数量很少，集中在一个文件便于对照。
#pragma warning disable MA0048

using Bladesmith2048.scripts.console;

namespace Bladesmith2048.scripts.console.handlers;

/// <summary>列出命令或查看单条命令用法。</summary>
public sealed class HelpConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        var commands = context.Service.Commands
            .Where(static command => !command.Hidden)
            .ToArray();

        if (args.Count > 0)
        {
            var query = string.Join(' ', args);
            var matches = commands
                .Where(command => string.Equals(command.Name, query, StringComparison.OrdinalIgnoreCase) ||
                                  command.Aliases.Any(alias =>
                                      string.Equals(alias, query, StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            if (matches.Length == 0)
            {
                return ValueTask.FromResult(ConsoleCommandResult.Fail($"未知命令: {query}"));
            }

            foreach (var command in matches)
                WriteCommand(context.Output, command);

            return ValueTask.FromResult(ConsoleCommandResult.Ok());
        }

        foreach (var group in commands
                     .GroupBy(static command => command.Category, StringComparer.Ordinal)
                     .OrderBy(static group => group.Key, StringComparer.Ordinal))
        {
            context.Output.WriteLine($"[{group.Key}]");
            foreach (var command in group.OrderBy(static command => command.Order))
                WriteCommand(context.Output, command);
        }

        return ValueTask.FromResult(ConsoleCommandResult.Ok());
    }

    private static void WriteCommand(IConsoleOutput output, ConsoleCommandDescriptor command)
    {
        var usage = string.IsNullOrWhiteSpace(command.Usage) ? command.Name : command.Usage;
        output.WriteLine($"  {usage} — {command.Description}");
    }
}

/// <summary>清空控制台输出。</summary>
public sealed class ClearConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        context.Output.Clear();
        return ValueTask.FromResult(ConsoleCommandResult.Ok());
    }
}

/// <summary>原样输出参数。</summary>
public sealed class EchoConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        context.Output.WriteLine(string.Join(' ', args));
        return ValueTask.FromResult(ConsoleCommandResult.Ok());
    }
}

#pragma warning restore MA0048
