namespace Bladesmith2048.scripts.cqrs.chessboard.query.result;

/// <summary>
///     棋盘规则视图：当前生效的预设与剩余次数（不含格子）。
/// </summary>
public sealed class ChessboardRulesView
{
    /// <summary>当前规则预设 id。</summary>
    public required string ProfileId { get; init; }

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public required int Remaining { get; init; }
}
