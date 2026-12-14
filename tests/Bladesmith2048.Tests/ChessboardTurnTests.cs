using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.enums.move_outcome;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     移动系统测试：方向判定、次数、被顶死与生成。
/// </summary>
/// <remarks>
///     <see cref="ChessboardMoveSystem.TryMoveAsync" /> 需要查询/写命令（依赖架构），
///     这里按它内部同一条链路组合系统验证：读盘 → 合并 → 掷块 → 落库 → 扣次数。
/// </remarks>
public class ChessboardTurnTests
{
    [Fact]
    public void FourWay_RejectsDiagonal()
    {
        var model = Boards.Create(
            0, 0, 0, 0,
            0, 2, 0, 0,
            0, 0, 2, 0,
            0, 0, 0, 0);

        var outcome = Turn(model, MoveDirection.LeftUp);

        Assert.Equal(MoveOutcome.DirectionNotAllowed, outcome);
        Assert.Equal(2, Boards.Cell(model, 1, 1));
        Assert.Equal(2, Boards.Cell(model, 2, 2));
    }

    [Fact]
    public void EightWay_AllowsDiagonal()
    {
        var model = Boards.Create(
            0, 0, 0, 0,
            0, 2, 0, 0,
            0, 0, 2, 0,
            0, 0, 0, 0);
        model.Configure(ChessboardProfile.EightWayEndless);

        var outcome = Turn(model, MoveDirection.LeftUp);

        Assert.Equal(MoveOutcome.Moved, outcome);
        Assert.Equal(4, Boards.Cell(model, 0, 0));
        // 新块可能落回刚腾空的格子，验证合并落点与生成后的总数。
        Assert.Equal(2, Boards.FilledCount(model));
    }

    [Fact]
    public void LimitedBudget_StopsAfterSuccessfulMove()
    {
        var model = Boards.Create(
            2, 2, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);
        model.Configure(ChessboardProfile.Classic4Endless with { InitialMoves = 1 });
        model.ResetBudget();

        var first = Turn(model, MoveDirection.Left);
        var second = Turn(model, MoveDirection.Left);

        Assert.Equal(MoveOutcome.Moved, first);
        Assert.Equal(0, model.Remaining);
        Assert.Equal(MoveOutcome.NoMovesLeft, second);
    }

    [Fact]
    public void BlockedMove_DoesNotConsumeBudget()
    {
        var model = Boards.Create(
            2, 4, 2, 4,
            4, 2, 4, 2,
            2, 4, 2, 4,
            4, 2, 4, 2);
        model.Configure(ChessboardProfile.Classic4Endless with { InitialMoves = 5 });
        model.ResetBudget();

        var outcome = Turn(model, MoveDirection.Left);

        Assert.Equal(MoveOutcome.Blocked, outcome);
        Assert.Equal(5, model.Remaining);
    }

    [Fact]
    public void SuccessfulMove_SpawnsOneNewTile()
    {
        var model = Boards.Create(
            0, 0, 0, 2,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0);
        model.Configure(ChessboardProfile.Classic4Endless with { TwoChance = 1.0 });

        var outcome = Turn(model, MoveDirection.Left);

        Assert.Equal(MoveOutcome.Moved, outcome);
        Assert.Equal(2, Boards.Cell(model, 0, 0));
        Assert.Equal(2, Boards.FilledCount(model));
        Assert.All(model.Cells.ToArray(), static tile => Assert.Contains(tile.Tier, new[] { 0, 2 }));
    }

    /// <summary>按 <see cref="ChessboardMoveSystem" /> 的同一条链路走一步，返回结果。</summary>
    private static MoveOutcome Turn(ChessboardModel model, MoveDirection direction)
    {
        if (!model.Allows(direction))
            return MoveOutcome.DirectionNotAllowed;

        if (!model.CanMove)
            return MoveOutcome.NoMovesLeft;

        var cells = Boards.Tiles(model);
        if (!ChessboardMerger.Move(cells, Boards.Lines(model, direction)))
            return MoveOutcome.Blocked;

        Boards.TrySpawn(cells, model.Profile.TwoChance);

        model.SetCells(cells);
        model.ConsumeMove();
        return MoveOutcome.Moved;
    }
}
