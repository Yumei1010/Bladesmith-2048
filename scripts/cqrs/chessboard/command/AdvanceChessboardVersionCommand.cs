using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     顶层有效棋盘变更提交时递增 <see cref="ChessboardModel.StateVersion" />。
/// </summary>
public sealed class AdvanceChessboardVersionCommand()
    : AbstractAsyncCommand<EmptyCommandInput, long>(new EmptyCommandInput()), ITraceSummaryProvider
{
    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result) =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["stateVersion"] = result };

    protected override Task<long> OnExecuteAsync(EmptyCommandInput input)
    {
        var model = this.GetModel<ChessboardModel>()!;
        model.AdvanceVersion();
        return Task.FromResult(model.StateVersion);
    }
}
