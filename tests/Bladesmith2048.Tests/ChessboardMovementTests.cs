using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.Tests;

public sealed class ChessboardMovementTests
{
    [Theory]
    [InlineData(MoveDirection.Left)]
    [InlineData(MoveDirection.Right)]
    [InlineData(MoveDirection.Up)]
    [InlineData(MoveDirection.Down)]
    [InlineData(MoveDirection.LeftUp)]
    [InlineData(MoveDirection.RightUp)]
    [InlineData(MoveDirection.LeftDown)]
    [InlineData(MoveDirection.RightDown)]
    public void Trace_AccountsForEverySource_AndReconstructsTheMergedBoard(MoveDirection direction)
    {
        var model = Boards.Create(
            2, 0, 0, 2,
            0, 2, 0, 0,
            0, 0, 2, 0,
            4, 0, 0, 4);
        var before = Boards.Tiles(model);
        var after = before.ToArray();
        var movements = new List<ChessboardTileMovement>();

        new ChessboardMergeSystem().Move(after, Boards.Lines(model, direction), movements);

        Assert.Equal(Boards.FilledCount(model), movements.Count);
        Assert.Equal(movements.Count, movements.Select(static movement => movement.SourceIndex).Distinct().Count());
        var reconstructed = new int[after.Length];
        foreach (var movement in movements)
        {
            Assert.False(before[movement.SourceIndex].IsEmpty);
            reconstructed[movement.TargetIndex] += before[movement.SourceIndex].Tier;
        }

        Assert.Equal(after.Select(static tile => tile.Tier), reconstructed);
        Assert.Equal(after.Count(static tile => !tile.IsEmpty),
            movements.Count(static movement => !movement.MergesIntoTarget));
    }

    [Fact]
    public void Trace_PreservesBothPairs_WhenAConsumedSourceIndexIsAlsoATarget()
    {
        var model = Boards.Create(2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var cells = Boards.Tiles(model);
        var movements = new List<ChessboardTileMovement>();

        new ChessboardMergeSystem().Move(cells, Boards.Lines(model, MoveDirection.Left), movements);

        Assert.Equal(new[]
        {
            new ChessboardTileMovement(0, 0, false),
            new ChessboardTileMovement(1, 0, true),
            new ChessboardTileMovement(2, 1, false),
            new ChessboardTileMovement(3, 1, true)
        }, movements);
        Assert.Equal(new[] { 4, 4, 0, 0 }, cells.Take(4).Select(static tile => tile.Tier));
    }
}
