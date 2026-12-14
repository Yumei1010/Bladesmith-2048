using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;

namespace Bladesmith2048.Tests;

/// <summary>
///     几何纯领域算法测试：线表数量/长度、每方向覆盖全格子、方位向量与按尺寸不可变缓存。
/// </summary>
public class ChessboardGeometrySystemTests
{
    private static readonly MoveDirection[] Orthogonal =
        [MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right];

    private static readonly MoveDirection[] Diagonal =
        [MoveDirection.LeftUp, MoveDirection.LeftDown, MoveDirection.RightUp, MoveDirection.RightDown];

    [Fact]
    public void Square4_OrthogonalHasFourLinesOfLengthFour()
    {
        const int rows = 4;
        const int cols = 4;

        foreach (var direction in Orthogonal)
        {
            var lines = ChessboardGeometry.Lines(rows, cols, direction);

            Assert.Equal(4, lines.Length);
            Assert.All(lines, line => Assert.Equal(4, line.Length));
        }
    }

    [Fact]
    public void Square4_DiagonalHasSevenLines()
    {
        const int rows = 4;
        const int cols = 4;

        foreach (var direction in Diagonal)
            Assert.Equal(7, ChessboardGeometry.Lines(rows, cols, direction).Length);
    }

    [Fact]
    public void Rectangular_OrthogonalLineCountFollowsPerpendicularEdge()
    {
        const int rows = 4;
        const int cols = 5;

        foreach (var direction in new[] { MoveDirection.Up, MoveDirection.Down })
        {
            var lines = ChessboardGeometry.Lines(rows, cols, direction);

            Assert.Equal(5, lines.Length);                       // 每列一条线
            Assert.All(lines, line => Assert.Equal(4, line.Length));
        }

        foreach (var direction in new[] { MoveDirection.Left, MoveDirection.Right })
        {
            var lines = ChessboardGeometry.Lines(rows, cols, direction);

            Assert.Equal(4, lines.Length);                       // 每行一条线
            Assert.All(lines, line => Assert.Equal(5, line.Length));
        }
    }

    [Fact]
    public void Rectangular_DiagonalLineCountIsRowsPlusColsMinusOne()
    {
        const int rows = 4;
        const int cols = 5;

        foreach (var direction in Diagonal)
            Assert.Equal(4 + 5 - 1, ChessboardGeometry.Lines(rows, cols, direction).Length);
    }

    [Fact]
    public void Lines_CoverEveryCellExactlyOncePerDirection()
    {
        const int rows = 5;
        const int cols = 4;
        var expected = Enumerable.Range(0, rows * cols).ToArray();

        foreach (var direction in Enum.GetValues<MoveDirection>())
        {
            var covered = ChessboardGeometry.Lines(rows, cols, direction)
                .SelectMany(static line => line)
                .Order()
                .ToArray();

            Assert.Equal(expected, covered);
        }
    }

    [Fact]
    public void Lines_StartAtTheFarEdgeAndAreAdjacent()
    {
        const int rows = 3;
        const int cols = 4;
        var line = ChessboardGeometry.Lines(rows, cols, MoveDirection.Up).Single(candidate => candidate.Contains(0 * cols + 2));

        // Up 的线从最上排出发，向下逐个相邻，且长度等于行数
        Assert.Equal(new[] { 2, 6, 10 }, line);
    }

    [Fact]
    public void Lines_ReturnSameImmutableBackingArrayForSameSize()
    {
        var firstDirection = ChessboardGeometry.Lines(4, 4, MoveDirection.Left);
        var secondDirection = ChessboardGeometry.Lines(4, 4, MoveDirection.Left);
        Assert.True(firstDirection.Equals(secondDirection));

        var firstAll = ChessboardGeometry.Lines(4, 4);
        var secondAll = ChessboardGeometry.Lines(4, 4);
        Assert.True(firstAll.Equals(secondAll));
    }

    [Fact]
    public void Lines_AreIndependentBetweenSizes()
    {
        var small = ChessboardGeometry.Lines(4, 4, MoveDirection.Up);
        var large = ChessboardGeometry.Lines(5, 5, MoveDirection.Up);

        Assert.False(small.Equals(large));
        Assert.Equal(4, small.Length);
        Assert.Equal(5, large.Length);
    }

    [Fact]
    public void VectorOf_CoversAllDirectionsWithDistinctVectors()
    {
        var vectors = Enum.GetValues<MoveDirection>().Select(ChessboardGeometry.VectorOf).ToArray();

        Assert.All(vectors, static vector => Assert.NotEqual((0, 0), vector));
        Assert.Equal(vectors.Length, vectors.Distinct().Count());
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 17)]
    public void Lines_RejectOutOfRangeSize(int rows, int cols)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ChessboardGeometry.Lines(rows, cols));
    }
}
