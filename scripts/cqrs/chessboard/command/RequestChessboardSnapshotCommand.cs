using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     请求交付当前棋盘一致快照（用于 UI 首帧展示与重同步），结果通过 <c>ChessboardSnapshotReadyEvent</c> 投递。
/// </summary>
public sealed class RequestChessboardSnapshotCommand(string? requestId = null)
    : AbstractAsyncCommand, IIdentifiableRequest
{
    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    protected override Task OnExecuteAsync() =>
        this.GetSystem<ChessboardStartSystem>()!.RequestSnapshotAsync(RequestId);
}
