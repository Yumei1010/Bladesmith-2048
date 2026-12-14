using System.Collections.Immutable;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.domain.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>
///     棋盘状态变化事件：移动成功、开新局或尺寸变化重开提交完成后在执行门内发出。
/// </summary>
public sealed class ChessboardChangedEvent
{
    public required ChessboardView View { get; init; }

    // 开新局等整体重置不提供 PreviousView，视图立即打断动画并重建。
    public ChessboardView? PreviousView { get; init; }

    public ImmutableArray<ChessboardTileMovement> Movements { get; init; } = ImmutableArray<ChessboardTileMovement>.Empty;

    public long StateVersion => View.StateVersion;
}
