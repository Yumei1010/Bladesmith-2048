using System.Collections.Immutable;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query.result;

/// <summary>
///     棋盘只读视图：包含尺寸、不可变显示等级数组、剩余次数与状态版本。
/// </summary>
public sealed class ChessboardView
{
    public required int Rows { get; init; }

    public required int Cols { get; init; }

    /// <summary>不可变格子显示等级，行优先（<c>index = row * Cols + col</c>），0 表示空。</summary>
    public required ImmutableArray<int> Cells { get; init; }

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public required int Remaining { get; init; }

    /// <summary>对应 <see cref="ChessboardModel.StateVersion" />，用于防旧快照覆盖新状态。</summary>
    public long StateVersion { get; init; }

    public int CellCount => Rows * Cols;

    public static ChessboardView From(
        ChessboardTile[] cells,
        int rows,
        int cols,
        int remaining,
        long stateVersion = 0)
    {
        var builder = ImmutableArray.CreateBuilder<int>(cells.Length);
        for (var index = 0; index < cells.Length; index++)
        {
            builder.Add(cells[index].Tier);
        }

        return new ChessboardView
        {
            Rows = rows,
            Cols = cols,
            Cells = builder.MoveToImmutable(),
            Remaining = remaining,
            StateVersion = stateVersion
        };
    }

    public static ChessboardView From(ChessboardModel model)
    {
        var builder = ImmutableArray.CreateBuilder<int>(model.CellCount);
        for (var index = 0; index < model.CellCount; index++)
        {
            builder.Add(model[index].Tier);
        }

        return new ChessboardView
        {
            Rows = model.Rows,
            Cols = model.Cols,
            Cells = builder.MoveToImmutable(),
            Remaining = model.Remaining,
            StateVersion = model.StateVersion
        };
    }
}
