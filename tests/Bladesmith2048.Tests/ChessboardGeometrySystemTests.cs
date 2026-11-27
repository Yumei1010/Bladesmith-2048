using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     几何系统测试：线表数量/长度、每方向覆盖全格子、方位向量与按尺寸缓存。
/// </summary>
public class ChessboardGeometrySystemTests
{
    private static readonly MoveDirection[] Orthogonal =
        [MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right];

    private static readonly MoveDirection[] Diagonal =
        [MoveDirection.LeftUp, MoveDirection.LeftDown, MoveDirection.RightUp, MoveDirection.RightDown];

    private static readonly ChessboardGeometrySystem Geometry = new();

    [Fact]
    public void Square4_OrthogonalHasFourLinesOfLengthFour()
    {
        const int rows = 4;
        const int cols = 4;

        foreach (var direction in Orthogonal)
        {
            var lines = Geometry.Lines(rows, cols, direction);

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
            Assert.Equal(7, Geometry.Lines(rows, cols, direction).Length);
    }

    [Fact]
    public void Rectangular_OrthogonalLineCountFollowsPerpendicularEdge()
    {
        const int rows = 4;
        const int cols = 5;

        foreach (var direction in new[] { MoveDirection.Up, MoveDirection.Down })
        {
            var lines = Geometry.Lines(rows, cols, direction);

            Assert.Equal(5, lines.Length);                       // 每列一条线
            Assert.All(lines, line => Assert.Equal(4, line.Length));
        }

        foreach (var direction in new[] { MoveDirection.Left, MoveDirection.Right })
        {
            var lines = Geometry.Lines(rows, cols, direction);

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
            Assert.Equal(4 + 5 - 1, Geometry.Lines(rows, cols, direction).Length);
    }

    [Fact]
    public void Lines_CoverEveryCellExactlyOncePerDirection()
    {
        const int rows = 5;
        const int cols = 4;
        var expected = Enumerable.Range(0, rows * cols).ToArray();

        foreach (var direction in Enum.GetValues<MoveDirection>())
        {
            var covered = Geometry.Lines(rows, cols, direction)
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
        var line = Geometry.Lines(rows, cols, MoveDirection.Up).Single(candidate => candidate.Contains(0 * cols + 2));

        // Up 的线从最上排出发，向下逐个相邻，且长度等于行数
        Assert.Equal(new[] { 2, 6, 10 }, line);
    }

    [Fact]
    public void Lines_ReturnSameArrayForSameSize()
    {
        Assert.Same(
            Geometry.Lines(4, 4, MoveDirection.Left),
            Geometry.Lines(4, 4, MoveDirection.Left));

        Assert.Same(Geometry.Lines(4, 4), Geometry.Lines(4, 4));
    }

    [Fact]
    public void Lines_AreIndependentBetweenSizes()
    {
        var small = Geometry.Lines(4, 4, MoveDirection.Up);
        var large = Geometry.Lines(5, 5, MoveDirection.Up);

        Assert.NotSame(small, large);
        Assert.Equal(4, small.Length);
        Assert.Equal(5, large.Length);
    }

    [Fact]
    public void VectorOf_CoversAllDirectionsWithDistinctVectors()
    {
        var vectors = Enum.GetValues<MoveDirection>().Select(ChessboardGeometrySystem.VectorOf).ToArray();

        Assert.All(vectors, static vector => Assert.NotEqual((0, 0), vector));
        Assert.Equal(vectors.Length, vectors.Distinct().Count());
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 17)]
    public void Lines_RejectOutOfRangeSize(int rows, int cols)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Geometry.Lines(rows, cols));
    }
}
