using Bladesmith2048.scripts.domain.chessboard;

namespace Bladesmith2048.scripts.model.chessboard;

/// <summary>
///     棋盘写前轻量快照：供顶层执行门在步骤中途异常时原子还原 <see cref="ChessboardModel" />。
/// </summary>
public sealed class ChessboardMemento
{
    internal ChessboardMemento(
        ChessboardProfile profile,
        ChessboardTile[] cells,
        int remaining,
        long stateVersion)
    {
        Profile = profile;
        Cells = cells;
        Remaining = remaining;
        StateVersion = stateVersion;
    }

    internal ChessboardProfile Profile { get; }

    internal ChessboardTile[] Cells { get; }

    internal int Remaining { get; }

    internal long StateVersion { get; }
}
