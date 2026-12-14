using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Query;

namespace Bladesmith2048.scripts.cqrs.chessboard.query;

/// <summary>
///     原子读取棋盘当前剩余移动次数。
/// </summary>
public sealed class GetChessboardRemainingQuery : AbstractAsyncQuery<int>, ITraceSummaryProvider
{
    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result) =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["remaining"] = result };

    protected override Task<int> OnDoAsync() =>
        Task.FromResult(this.GetModel<ChessboardModel>()!.Remaining);
}
