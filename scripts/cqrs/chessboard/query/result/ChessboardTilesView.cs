using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query.result;

/// <summary>
///     棋盘块视图：域内读模型，供命令/系统取整盘块与当前预设（含隐藏属性）。
/// </summary>
/// <remarks>
///     视图层用 <see cref="ChessboardView" />（只含显示等级）；需要成分、预设等域内数据时用本视图。
/// </remarks>
public sealed class ChessboardTilesView
{
    /// <summary>整盘块，行优先（<c>index = row * Cols + col</c>）。</summary>
    public required ChessboardTile[] Tiles { get; init; }

    /// <summary>当前规则预设。</summary>
    public required ChessboardProfile Profile { get; init; }

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public required int Remaining { get; init; }

    /// <summary>是否还能移动（导出自 Model，公式只在 Model 一份）。</summary>
    public required bool CanMove { get; init; }

    /// <summary>行数。</summary>
    public int Rows => Profile.Rows;

    /// <summary>列数。</summary>
    public int Cols => Profile.Cols;

    /// <summary>格子总数。</summary>
    public int CellCount => Profile.CellCount;

    /// <summary>从棋盘模型导出域内视图。</summary>
    /// <param name="model">棋盘模型。</param>
    public static ChessboardTilesView From(ChessboardModel model) =>
        new()
        {
            Tiles = model.Cells.ToArray(),
            Profile = model.Profile,
            Remaining = model.Remaining,
            CanMove = model.CanMove
        };
}
