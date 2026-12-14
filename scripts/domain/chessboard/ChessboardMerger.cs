using System.Collections.Immutable;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     棋盘合并纯领域算法：按给定不可变线表对工作缓冲执行「逐线挤压 + 同等级单次合并」。
/// </summary>
public static class ChessboardMerger
{
    /// <summary>按线表就地更新调用方拥有的工作缓冲，返回是否有方块发生移动或合并。</summary>
    public static bool Move(
        Span<ChessboardTile> cells,
        ImmutableArray<ImmutableArray<int>> lines,
        ICollection<ChessboardTileMovement>? movements = null)
    {
        var moved = false;

        foreach (var line in lines)
        {
            moved |= MergeLine(cells, line.AsSpan(), movements);
        }

        return moved;
    }

    /// <summary>
    ///     就地挤压并合并一条线；写位置始终不越过读位置，每格一回合最多合并一次。
    /// </summary>
    public static bool MergeLine(
        Span<ChessboardTile> cells,
        ReadOnlySpan<int> line,
        ICollection<ChessboardTileMovement>? movements = null)
    {
        var write = 0;
        var lastTile = ChessboardTile.Empty;
        var lastIndex = -1;
        var merged = false;
        var moved = false;

        foreach (var index in line)
        {
            var tile = cells[index];
            if (tile.IsEmpty)
            {
                continue;
            }

            if (!merged && !lastTile.IsEmpty && tile.Tier == lastTile.Tier)
            {
                lastTile = lastTile.Merge(tile);
                cells[lastIndex] = lastTile;
                movements?.Add(new ChessboardTileMovement(index, lastIndex, MergesIntoTarget: true));
                merged = true;
                moved = true;
                continue;
            }

            var target = line[write++];
            cells[target] = tile;
            movements?.Add(new ChessboardTileMovement(index, target, MergesIntoTarget: false));

            lastTile = tile;
            lastIndex = target;
            merged = false;
            moved |= target != index;
        }

        while (write < line.Length)
        {
            var index = line[write++];
            if (cells[index].IsEmpty)
            {
                continue;
            }

            cells[index] = ChessboardTile.Empty;
            moved = true;
        }

        return moved;
    }
}
