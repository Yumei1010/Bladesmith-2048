using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子设置棋盘剩余移动次数，并在追踪日志中记录修改前后值。
/// </summary>
public sealed class SetChessboardRemainingCommand : AbstractAsyncCommand, ITraceSummaryProvider
{
    private int _before;

    public required int Remaining { get; init; }

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["value"] = Remaining };

    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result) =>
        new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["before"] = _before,
            ["after"] = Remaining
        };

    protected override Task OnExecuteAsync()
    {
        var model = this.GetModel<ChessboardModel>()!;
        _before = model.Remaining;
        model.SetRemaining(Remaining);
        return Task.CompletedTask;
    }
}
