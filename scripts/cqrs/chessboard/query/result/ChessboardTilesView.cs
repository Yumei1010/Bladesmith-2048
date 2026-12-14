using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query.result;

/// <summary>
///     棋盘块域内视图：供命令与业务系统读取整盘工作副本、预设、剩余次数与状态版本。
/// </summary>
public sealed class ChessboardTilesView
{
    public required ChessboardTile[] Tiles { get; init; }

    public required ChessboardProfile Profile { get; init; }

    public required int Remaining { get; init; }

    public required bool CanMove { get; init; }

    public long StateVersion { get; init; }

    public int Rows => Profile.Rows;

    public int Cols => Profile.Cols;

    public int CellCount => Profile.CellCount;

    public static ChessboardTilesView From(ChessboardModel model) =>
        new()
        {
            Tiles = model.Cells.ToArray(),
            Profile = model.Profile,
            Remaining = model.Remaining,
            CanMove = model.CanMove,
            StateVersion = model.StateVersion
        };
}
