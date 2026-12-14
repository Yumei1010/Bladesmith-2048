namespace Bladesmith2048.scripts.cqrs.chessboard.events;

/// <summary>棋盘规则切换事件。</summary>
public sealed class ChessboardRulesChangedEvent
{
    public required string ProfileId { get; init; }

    public required int Remaining { get; init; }

    public long StateVersion { get; init; }
}
