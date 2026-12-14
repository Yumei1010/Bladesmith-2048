using Bladesmith2048.scripts.framework.execution;

namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>
///     棋盘顶层业务请求轻量回执事件：供视图按 <see cref="RequestId" /> 统一结束等待并响应拒绝/失败。
/// </summary>
public sealed class ChessboardRequestResultEvent
{
    public required string RequestId { get; init; }

    public required string Operation { get; init; }

    public required OperationOutcome Outcome { get; init; }

    public string? Reason { get; init; }
}
