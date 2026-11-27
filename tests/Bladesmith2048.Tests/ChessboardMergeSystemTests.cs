using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     合并系统测试：挤压、合并上限与 8 个方向的几何走向，全是纯逻辑。
/// </summary>
public class ChessboardMergeSystemTests
{
    [Fact]
    public void Move_Left_MergesEqualPair()
    {
        var model = Boards.Create(
            2, 2, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        var moved = Merge(model, MoveDirection.Left);

        Assert.True(moved);
        Assert.Equal(new[] { 4, 0, 0, 0 }, Boards.Row(model, 0));
    }

    [Fact]
    public void Move_Left_MergesEachPairOnlyOnce()
    {
        var model = Boards.Create(
            2, 2, 2, 2,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.Left);

        Assert.Equal(new[] { 4, 4, 0, 0 }, Boards.Row(model, 0));
    }

    [Fact]
    public void Move_Left_DoesNotChainMerge()
    {
        var model = Boards.Create(
            4, 4, 8, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.Left);

        Assert.Equal(new[] { 8, 8, 0, 0 }, Boards.Row(model, 0));
    }

    [Fact]
    public void Move_Right_PushesToFarSide()
    {
        var model = Boards.Create(
            2, 0, 0, 2,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.Right);

        Assert.Equal(new[] { 0, 0, 0, 4 }, Boards.Row(model, 0));
    }

    [Fact]
    public void Move_Up_MergesColumn()
    {
        var model = Boards.Create(
            2, 0, 0, 0,
            2, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.Up);

        Assert.Equal(4, Boards.Cell(model, 0, 0));
        Assert.Equal(0, Boards.Cell(model, 1, 0));
    }

    [Fact]
    public void Move_Down_MergesColumnTowardBottom()
    {
        var model = Boards.Create(
            2, 0, 0, 0,
            0, 0, 0, 0,
            2, 0, 0, 0,
            2, 0, 0, 0);

        Merge(model, MoveDirection.Down);

        // 自下往上依次是 2、2、2：底格合出 4，剩下的 2 落到它上一格
        Assert.Equal(4, Boards.Cell(model, 3, 0));
        Assert.Equal(2, Boards.Cell(model, 2, 0));
        Assert.Equal(0, Boards.Cell(model, 1, 0));
        Assert.Equal(0, Boards.Cell(model, 0, 0));
    }

    [Fact]
    public void Move_BlockedBoard_ReportsNoMovement()
    {
        var model = Boards.Create(
            2, 4, 2, 4,
            4, 2, 4, 2,
            2, 4, 2, 4,
            4, 2, 4, 2);

        var moved = Merge(model, MoveDirection.Left);

        Assert.False(moved);
    }

    [Fact]
    public void Move_TwiceInSameDirection_SecondMoveReportsNoMovement()
    {
        var model = Boards.Create(
            2, 2, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);

        var firstMoved = Merge(model, MoveDirection.Left);
        var secondMoved = Merge(model, MoveDirection.Left);

        Assert.True(firstMoved);
        Assert.Equal(new[] { 4, 0, 0, 0 }, Boards.Row(model, 0));
        Assert.False(secondMoved);
    }

    [Fact]
    public void Move_LeftUp_MergesAlongMainDiagonal()
    {
        var model = Boards.Create(
            0, 0, 0, 0,
            0, 2, 0, 0,
            0, 0, 2, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.LeftUp);

        Assert.Equal(4, Boards.Cell(model, 0, 0));
        Assert.Equal(0, Boards.Cell(model, 1, 1));
        Assert.Equal(0, Boards.Cell(model, 2, 2));
    }

    [Fact]
    public void Move_RightDown_PushesToBottomRightCorner()
    {
        var model = Boards.Create(
            2, 0, 0, 0,
            0, 2, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 2);

        Merge(model, MoveDirection.RightDown);

        Assert.Equal(4, Boards.Cell(model, 3, 3));
        Assert.Equal(2, Boards.Cell(model, 2, 2));
        Assert.Equal(0, Boards.Cell(model, 1, 1));
        Assert.Equal(0, Boards.Cell(model, 0, 0));
    }

    [Fact]
    public void Move_RightUp_MergesAlongAntiDiagonal()
    {
        var model = Boards.Create(
            0, 0, 0, 0,
            0, 0, 2, 0,
            0, 2, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.RightUp);

        Assert.Equal(4, Boards.Cell(model, 0, 3));
        Assert.Equal(0, Boards.Cell(model, 1, 2));
        Assert.Equal(0, Boards.Cell(model, 2, 1));
    }

    [Fact]
    public void Move_LeftDown_MergesTowardBottomLeft()
    {
        var model = Boards.Create(
            0, 0, 0, 0,
            0, 0, 2, 0,
            0, 2, 0, 0,
            0, 0, 0, 0);

        Merge(model, MoveDirection.LeftDown);

        Assert.Equal(4, Boards.Cell(model, 3, 0));
    }

    [Fact]
    public void Move_Left_MergesOnRectangularBoard()
    {
        // 4×5：行跨度为 5，合并必须按 model.Cols 而不是写死的 4 走
        var model = Boards.CreateSized(4, 5,
            2, 0, 0, 0, 2,
            0, 0, 0, 0, 0,
            0, 2, 0, 2, 0,
            0, 0, 0, 0, 0);

        var moved = Merge(model, MoveDirection.Left);

        Assert.True(moved);
        Assert.Equal(4, Boards.Cell(model, 0, 0));
        Assert.Equal(4, Boards.Cell(model, 2, 0));
        Assert.Equal(0, Boards.Cell(model, 0, 4));
        Assert.Equal(0, Boards.Cell(model, 2, 3));
    }

    /// <summary>取线表后交给合并系统，结果写回模型（等价于命令里的编排）。</summary>
    private static bool Merge(ChessboardModel model, MoveDirection direction)
    {
        var cells = Boards.Tiles(model);
        var moved = new ChessboardMergeSystem().Move(cells, Boards.Lines(model, direction));
        model.SetCells(cells);
        return moved;
    }

    [Fact]
    public void MergeLine_TrailingCellsAreCleared()
    {
        var merge = new ChessboardMergeSystem();
        var cells = new[] { ChessboardTile.Empty, new ChessboardTile(2), ChessboardTile.Empty, ChessboardTile.Empty };
        Span<int> line = [0, 1, 2, 3];

        var moved = merge.MergeLine(cells, line);

        Assert.True(moved);
        Assert.Equal(new[] { 2, 0, 0, 0 }, cells.Select(static tile => tile.Tier).ToArray());
    }
}
