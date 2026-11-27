namespace Bladesmith2048.scripts.enums.move_outcome;

/// <summary>一次移动尝试的结果。</summary>
public enum MoveOutcome
{
    /// <summary>移动成功，棋盘已变化。</summary>
    Moved,

    /// <summary>该方向没有方块能移动。</summary>
    Blocked,

    /// <summary>移动次数已用尽。</summary>
    NoMovesLeft,

    /// <summary>当前规则不允许该方向。</summary>
    DirectionNotAllowed
}
