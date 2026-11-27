using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘几何系统：按行列数构建 8 个方向的线表并缓存，换局不重建。
/// </summary>
/// <remarks>
///     线表是尺寸的纯函数，本系统只负责「尺寸 → 线表」的构建与校验；对局数据在 <see cref="ChessboardModel" />。
///     调用方按自己的棋盘尺寸索取线表，所以不存在「拿错尺寸的线表」这种可能。
/// </remarks>
public sealed class ChessboardGeometrySystem : AbstractSystem
{
    private readonly Dictionary<(int Rows, int Cols), int[][][]> _cache = [];

    /// <inheritdoc />
    protected override void OnInit()
    {
    }

    /// <summary>
    ///     某个方向上的全部线：<c>Lines[第几条线][沿线第几格] = 格子下标</c>。
    /// </summary>
    /// <remarks>每条线从该方向的尽头出发，按「由近到远」排列。</remarks>
    /// <param name="rows">行数。</param>
    /// <param name="cols">列数。</param>
    /// <param name="direction">移动方向。</param>
    /// <returns>该方向的线表，同一尺寸始终返回同一份数组。</returns>
    public int[][] Lines(int rows, int cols, MoveDirection direction) =>
        GetLines(rows, cols)[(int)direction];

    /// <summary>某个尺寸的全部 8 向线表：<c>Lines[方向][第几条线][沿线第几格]</c>。</summary>
    public int[][][] Lines(int rows, int cols) => GetLines(rows, cols);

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
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown move direction")
    };

    private int[][][] GetLines(int rows, int cols)
    {
        ChessboardProfile.ValidateEdges(rows, cols);

        if (_cache.TryGetValue((rows, cols), out var cached))
            return cached;

        var lines = BuildLines(rows, cols);
        _cache[(rows, cols)] = lines;
        return lines;
    }

    private static int[][][] BuildLines(int rows, int cols)
    {
        var directions = Enum.GetValues<MoveDirection>();
        var lines = new int[directions.Length][][];
        var capacity = Math.Max(rows, cols);

        foreach (var direction in directions)
        {
            var (dr, dc) = VectorOf(direction);
            var perDirection = new List<int[]>();

            for (var row = 0; row < rows; row++)
                for (var col = 0; col < cols; col++)
                {
                    // 线起点 = 该方向上再往前一格就出界的格子；矩形盘同样成立
                    if (Inside(rows, cols, row + dr, col + dc))
                        continue;

                    var line = new List<int>(capacity);
                    var (r, c) = (row, col);
                    while (Inside(rows, cols, r, c))
                    {
                        line.Add(Index(r, c, cols));
                        r -= dr;
                        c -= dc;
                    }

                    perDirection.Add(line.ToArray());
                }

            lines[(int)direction] = perDirection.ToArray();
        }

        return lines;
    }

    private static int Index(int row, int col, int cols) => row * cols + col;

    private static bool Inside(int rows, int cols, int row, int col) =>
        row >= 0 && row < rows && col >= 0 && col < cols;
}
