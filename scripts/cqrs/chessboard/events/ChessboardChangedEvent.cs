using Bladesmith2048.scripts.cqrs.chessboard.query.result;

namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>
///     棋盘状态变化事件：移动成功、开新局或因尺寸变化重开时发出，页面据此重绘。
/// </summary>
public sealed class ChessboardChangedEvent
{
    /// <summary>变化之后的棋盘视图。</summary>
    public required ChessboardView View { get; init; }
}
