// 棋盘命令共享方向解析与规则格式化，集中在一个文件便于维护。
#pragma warning disable MA0048

using Bladesmith2048.scripts.console;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.console.handlers;

/// <summary>列出所有规则 profile。</summary>
public sealed class RulesListConsoleCommandHandler : ConsoleCommandHandler
{
    public override ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        var profiles = ChessboardProfile.All.OrderBy(static profile => profile.Id, StringComparer.Ordinal);

        foreach (var profile in profiles)
            context.Output.WriteLine($"{profile.Id} — {Describe(profile)}");

        return ValueTask.FromResult(ConsoleCommandResult.Ok());
    }

    private static string Describe(ChessboardProfile profile)
    {
        var directions = profile.IsFourWay
            ? "4-way"
            : profile.IsEightWay
                ? "8-way"
                : "custom";

        return $"{directions}, budget={DescribeBudget(profile.InitialMoves)}";
    }

    private static string DescribeBudget(int remaining) =>
        remaining < 0 ? "unlimited" : remaining.ToString();
}

/// <summary>查看当前规则与剩余次数。</summary>
public sealed class RulesCurrentConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        var view = await context.Architecture.SendQueryAsync(new GetChessboardRulesQuery());
        var budget = view.Remaining < 0 ? "unlimited" : view.Remaining.ToString();
        context.Output.WriteLine($"profile={view.ProfileId}, budget={budget}");
        return ConsoleCommandResult.Ok();
    }
}

/// <summary>切换规则 profile。</summary>
public sealed class RulesSetConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 1)
        {
            return ConsoleCommandResult.Fail("用法: rules set <profileId>");
        }

        try
        {
            await context.Architecture.SendCommandAsync(new SetChessboardRulesCommand(
                new SetChessboardRulesCommandInput { ProfileId = args[0] }));
            context.Output.WriteLine($"规则已切换: {args[0]}");
            return ConsoleCommandResult.Ok();
        }
        catch (Exception exception)
        {
            return ConsoleCommandResult.Fail(exception.Message);
        }
    }

    public override IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix)
    {
        if (args.Count > 0)
            return [];

        return ChessboardProfile.All
            .Select(static profile => profile.Id)
            .Where(id => id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static id => id, StringComparer.Ordinal)
            .ToArray();
    }
}

/// <summary>开新局。</summary>
public sealed class NewConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        await context.Architecture.SendCommandAsync(new NewGameCommand());
        context.Output.WriteLine("新局已开始");
        return ConsoleCommandResult.Ok();
    }
}

/// <summary>移动一步。</summary>
public sealed class MoveConsoleCommandHandler : ConsoleCommandHandler
{
    private static readonly IReadOnlyDictionary<string, MoveDirection> _directions =
        new Dictionary<string, MoveDirection>(StringComparer.OrdinalIgnoreCase)
        {
            ["up"] = MoveDirection.Up,
            ["down"] = MoveDirection.Down,
            ["left"] = MoveDirection.Left,
            ["right"] = MoveDirection.Right,
            ["left_up"] = MoveDirection.LeftUp,
            ["up_left"] = MoveDirection.LeftUp,
            ["left_down"] = MoveDirection.LeftDown,
            ["down_left"] = MoveDirection.LeftDown,
            ["right_up"] = MoveDirection.RightUp,
            ["up_right"] = MoveDirection.RightUp,
            ["right_down"] = MoveDirection.RightDown,
            ["down_right"] = MoveDirection.RightDown
        };

    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        if (args.Count != 1 || !_directions.TryGetValue(args[0], out var direction))
        {
            return ConsoleCommandResult.Fail("用法: move <up|down|left|right|left_up|...>");
        }

        await context.Architecture.SendCommandAsync(new MoveChessboardCommand(
            new MoveChessboardCommandInput { Direction = direction }));
        context.Output.WriteLine($"已尝试移动: {args[0]}");
        return ConsoleCommandResult.Ok();
    }

    public override IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix)
    {
        if (args.Count > 0)
            return [];

        return _directions.Keys
            .Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();
    }
}

/// <summary>打印当前棋盘。</summary>
public sealed class CellsConsoleCommandHandler : ConsoleCommandHandler
{
    public override async ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args)
    {
        var view = await context.Architecture.SendQueryAsync(new GetChessboardQuery());

        for (var row = 0; row < view.Rows; row++)
        {
            var start = row * view.Cols;
            var values = new string[view.Cols];
            for (var col = 0; col < view.Cols; col++)
                values[col] = view.Cells[start + col].ToString();

            context.Output.WriteLine(string.Join('\t', values));
        }

        return ConsoleCommandResult.Ok();
    }
}

#pragma warning restore MA0048
