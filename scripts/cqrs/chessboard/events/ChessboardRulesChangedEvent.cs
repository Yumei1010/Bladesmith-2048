namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>棋盘规则切换事件。</summary>
public sealed class ChessboardRulesChangedEvent
{
    /// <summary>新规则预设 id。</summary>
    public required string ProfileId { get; init; }

    /// <summary>切换后的剩余移动次数；负数表示不限次数。</summary>
    public required int Remaining { get; init; }
}
