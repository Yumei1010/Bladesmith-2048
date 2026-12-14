using Bladesmith2048.scripts.cqrs.chessboard.query.result;

namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>
///     棋盘首次展示或重同步快照就绪事件：表示数据交付，不伪装成一次业务变化。
/// </summary>
public sealed class ChessboardSnapshotReadyEvent
{
    public required string RequestId { get; init; }

    public required long StateVersion { get; init; }

    public required ChessboardView View { get; init; }

    public required string ProfileId { get; init; }
}
