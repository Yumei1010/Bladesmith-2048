using System.Collections.Concurrent;
using System.Collections.Immutable;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     棋盘几何纯领域算法：按行列数构造 8 向遍历线表并以不可变只读结构缓存。
/// </summary>
public static class ChessboardGeometry
{
    private static readonly ConcurrentDictionary<(int Rows, int Cols), ImmutableArray<ImmutableArray<ImmutableArray<int>>>> _cache = new();

    /// <summary>
    ///     指定方向上的不可变线表：<c>Lines[第几条线][沿线第几格] = 格子下标</c>，每条线从方向尽头由近到远排列。
    /// </summary>
    public static ImmutableArray<ImmutableArray<int>> Lines(int rows, int cols, MoveDirection direction) =>
        Lines(rows, cols)[(int)direction];

    /// <summary>指定尺寸的全部 8 向不可变线表。</summary>
    public static ImmutableArray<ImmutableArray<ImmutableArray<int>>> Lines(int rows, int cols)
    {
        ChessboardProfile.ValidateEdges(rows, cols);
        return _cache.GetOrAdd((rows, cols), static key => BuildLines(key.Rows, key.Cols));
    }

    /// <summary>方向 → 单位向量（行向下为正，列向右为正）。</summary>
    /// <exception cref="ArgumentOutOfRangeException">方向值未定义时抛出。</exception>
    public static (int Dr, int Dc) VectorOf(MoveDirection direction) => direction switch
    {
        MoveDirection.Up => (-1, 0),
        MoveDirection.Down => (1, 0),
        MoveDirection.Left => (0, -1),
        MoveDirection.Right => (0, 1),
        MoveDirection.LeftUp => (-1, -1),
        MoveDirection.LeftDown => (1, -1),
        MoveDirection.RightUp => (-1, 1),
        MoveDirection.RightDown => (1, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown move direction.")
    };

    private static ImmutableArray<ImmutableArray<ImmutableArray<int>>> BuildLines(int rows, int cols)
    {
        var directions = Enum.GetValues<MoveDirection>();
        var result = ImmutableArray.CreateBuilder<ImmutableArray<ImmutableArray<int>>>(directions.Length);
        var capacity = Math.Max(rows, cols);

        foreach (var direction in directions)
        {
            result.Add(BuildDirectionLines(rows, cols, direction, capacity));
        }

        return result.MoveToImmutable();
    }

    private static ImmutableArray<ImmutableArray<int>> BuildDirectionLines(
        int rows,
        int cols,
        MoveDirection direction,
        int capacity)
    {
        var (dr, dc) = VectorOf(direction);
        var perDirection = ImmutableArray.CreateBuilder<ImmutableArray<int>>();

        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                // 线起点 = 该方向上再往前一格即出界的边缘格，矩形盘同样成立
                if (Inside(rows, cols, row + dr, col + dc))
                {
                    continue;
                }

                var line = ImmutableArray.CreateBuilder<int>(capacity);
                var (r, c) = (row, col);
                while (Inside(rows, cols, r, c))
                {
                    line.Add((r * cols) + c);
                    r -= dr;
                    c -= dc;
                }

                perDirection.Add(line.ToImmutable());
            }
        }

        return perDirection.ToImmutable();
    }

    private static bool Inside(int rows, int cols, int row, int col) =>
        row >= 0 && row < rows && col >= 0 && col < cols;
}
