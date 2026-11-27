using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query.result;

/// <summary>
///     棋盘视图：只含棋盘事实（尺寸、格子、剩余次数），不含规则预设等配置。
/// </summary>
/// <remarks>
///     查询结果与棋盘变化事件的载荷共用这一个只读视图；
///     构造走 <see cref="From" />，视图组件永远不需要接触模型。
/// </remarks>
public sealed class ChessboardView
{
    /// <summary>行数。</summary>
    public required int Rows { get; init; }

    /// <summary>列数。</summary>
    public required int Cols { get; init; }

    /// <summary>格子的显示等级，行优先（<c>index = row * Cols + col</c>），0 表示空。</summary>
    public required int[] Cells { get; init; }

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public required int Remaining { get; init; }

    /// <summary>格子总数。</summary>
    public int CellCount => Rows * Cols;

    /// <summary>从整盘块导出视图（命令算完直接通知视图时用）。</summary>
    /// <param name="cells">整盘块。</param>
    /// <param name="rows">行数。</param>
    /// <param name="cols">列数。</param>
    /// <param name="remaining">剩余移动次数。</param>
    public static ChessboardView From(ChessboardTile[] cells, int rows, int cols, int remaining)
    {
        var tiers = new int[cells.Length];
        for (var index = 0; index < cells.Length; index++)
            tiers[index] = cells[index].Tier;

        return new ChessboardView
        {
            Rows = rows,
            Cols = cols,
            Cells = tiers,
            Remaining = remaining
        };
    }

    /// <summary>从棋盘模型导出视图。</summary>
    /// <param name="model">棋盘模型。</param>
    /// <returns>当前棋盘的一次性只读视图。</returns>
    public static ChessboardView From(ChessboardModel model)
    {
        var cells = new int[model.CellCount];
        for (var index = 0; index < cells.Length; index++)
            cells[index] = model[index].Tier;

        return new ChessboardView
        {
            Rows = model.Rows,
            Cols = model.Cols,
            Cells = cells,
            Remaining = model.Remaining
        };
    }
}
