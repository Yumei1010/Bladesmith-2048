using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     棋盘模型测试：格子读写、规则切换（含尺寸变化）与移动次数。
/// </summary>
public class ChessboardModelTests
{
    [Fact]
    public void NewModel_UsesClassicProfileAndEmptyBoard()
    {
        var model = new ChessboardModel();

        Assert.Equal(ChessboardProfile.Classic4Endless.Id, model.Profile.Id);
        Assert.Equal(4, model.Rows);
        Assert.Equal(4, model.Cols);
        Assert.Equal(16, model.CellCount);
        Assert.All(model.Cells.ToArray(), static tile => Assert.True(tile.IsEmpty));
        Assert.Equal(-1, model.Remaining);
        Assert.True(model.CanMove);
    }

    [Fact]
    public void SetCell_WritesAtGivenIndex()
    {
        var model = new ChessboardModel();

        model.SetCell(model.Index(2, 3), new ChessboardTile(8));

        Assert.Equal(8, model[model.Index(2, 3)].Tier);
        Assert.True(model[model.Index(0, 0)].IsEmpty);
    }

    [Fact]
    public void ResetCells_KeepsSizeButClearsValues()
    {
        var model = new ChessboardModel();
        model.SetCell(model.Index(1, 1), new ChessboardTile(4));

        model.ResetCells();

        Assert.Equal(16, model.CellCount);
        Assert.All(model.Cells.ToArray(), static tile => Assert.True(tile.IsEmpty));
    }

    [Fact]
    public void Configure_SameSize_KeepsCellsAndDoesNotImplicitlyResetBudget()
    {
        var model = new ChessboardModel();
        model.SetCell(0, new ChessboardTile(2));
        model.ConsumeMove();

        model.Configure(ChessboardProfile.Classic4Limited100);

        Assert.Equal(2, model[0].Tier);
        Assert.Equal(-1, model.Remaining);
        Assert.False(model.CanMove);

        model.ResetBudget();
        Assert.Equal(100, model.Remaining);
        Assert.True(model.CanMove);
    }

    [Fact]
    public void Configure_WhenResized_RebuildsEmptyBoard()
    {
        var model = new ChessboardModel();
        model.SetCell(0, new ChessboardTile(2));

        model.Configure(ChessboardProfile.Classic4Endless with { Rows = 5, Cols = 4 });

        Assert.Equal(5, model.Rows);
        Assert.Equal(4, model.Cols);
        Assert.Equal(20, model.CellCount);
        Assert.All(model.Cells.ToArray(), static tile => Assert.True(tile.IsEmpty));
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 17)]
    public void Configure_RejectsOutOfRangeSize(int rows, int cols)
    {
        var model = new ChessboardModel();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => model.Configure(ChessboardProfile.Classic4Endless with { Rows = rows, Cols = cols }));
    }

    [Fact]
    public void Configure_无效预设_状态保持不变()
    {
        var model = new ChessboardModel();
        var beforeProfile = model.Profile;
        var beforeRemaining = model.Remaining;
        var beforeCells = model.Cells.ToArray();

        // 尺寸非法 → Validate 失败，模型完全不动
        Assert.Throws<ArgumentOutOfRangeException>(
            () => model.Configure(ChessboardProfile.Classic4Limited100 with { Rows = 1 }));

        Assert.Same(beforeProfile, model.Profile);
        Assert.Equal(beforeRemaining, model.Remaining);
        Assert.True(beforeCells.AsSpan().SequenceEqual(model.Cells));
    }

    [Fact]
    public void Configure_TwoChance非法_状态保持不变()
    {
        var model = new ChessboardModel();
        var beforeProfile = model.Profile;

        Assert.Throws<ArgumentOutOfRangeException>(
            () => model.Configure(ChessboardProfile.Classic4Endless with { TwoChance = 1.5 }));

        Assert.Same(beforeProfile, model.Profile);
    }

    [Fact]
    public void Configure_同尺寸切换_保盘不隐式改预算_显式ResetBudget才重置()
    {
        var model = new ChessboardModel();
        model.Configure(ChessboardProfile.Classic4Limited100 with { InitialMoves = 5 });
        model.ResetBudget();
        model.ConsumeMove();
        model.SetCell(0, new ChessboardTile(2).With(Elements.Fe, 10));
        var cellsBefore = model.Cells.ToArray();

        // 同尺寸换预设：只切配置与必要尺寸，不隐式重置剩余次数
        model.Configure(ChessboardProfile.Classic4Limited100);

        Assert.Equal(4, model.Remaining);
        Assert.True(cellsBefore.AsSpan().SequenceEqual(model.Cells));

        model.ResetBudget();
        Assert.Equal(100, model.Remaining);
    }

    [Fact]
    public void SetCell_AcceptsEmptyAndTiles()
    {
        var model = new ChessboardModel();

        // 成分与块不可分割：空格必然不带成分，非法状态在类型上不可表示
        model.SetCell(0, ChessboardTile.Empty);
        model.SetCell(0, new ChessboardTile(2).With(Elements.Fe, 10));

        Assert.Equal(2, model[0].Tier);
        Assert.Equal(10, model[0][Elements.Fe]);
    }

    [Fact]
    public void Allows_FollowsProfileDirections()
    {
        var model = new ChessboardModel();

        Assert.True(model.Allows(MoveDirection.Up));
        Assert.False(model.Allows(MoveDirection.LeftUp));

        model.Configure(ChessboardProfile.EightWayEndless);

        Assert.True(model.Allows(MoveDirection.LeftUp));
    }

    [Fact]
    public void ConsumeMove_StopsAtZero()
    {
        var model = new ChessboardModel();
        model.Configure(ChessboardProfile.Classic4Endless with { InitialMoves = 2 });
        model.ResetBudget();

        model.ConsumeMove();
        model.ConsumeMove();
        model.ConsumeMove();

        Assert.Equal(0, model.Remaining);
        Assert.False(model.CanMove);
    }

    [Fact]
    public void ConsumeMove_UnlimitedStaysUnlimited()
    {
        var model = new ChessboardModel();

        model.ConsumeMove();
        model.ConsumeMove();

        Assert.Equal(-1, model.Remaining);
        Assert.True(model.CanMove);
    }

    [Fact]
    public void Index_MapsRowMajorOrder()
    {
        var model = new ChessboardModel();

        Assert.Equal(0, model.Index(0, 0));
        Assert.Equal(3, model.Index(0, 3));
        Assert.Equal(4, model.Index(1, 0));
        Assert.Equal(15, model.Index(3, 3));
    }

    [Fact]
    public void Memento_RestoresProfileCellsRemainingAndStateVersion()
    {
        var model = new ChessboardModel();
        model.Configure(ChessboardProfile.Classic4Limited100);
        model.ResetBudget();
        model.SetCell(3, new ChessboardTile(4).With(Elements.Fe, 10));
        model.AdvanceVersion();
        var memento = model.CaptureMemento();

        // 破坏性修改（包括改尺寸与推进版本）
        model.Configure(ChessboardProfile.Classic4Endless with { Rows = 5, Cols = 5 });
        model.SetRemaining(2);
        model.AdvanceVersion();
        model.AdvanceVersion();

        model.RestoreMemento(memento);

        Assert.Equal(ChessboardProfile.Classic4Limited100.Id, model.Profile.Id);
        Assert.Equal(4, model.Rows);
        Assert.Equal(4, model.Cols);
        Assert.Equal(100, model.Remaining);
        Assert.Equal(1, model.StateVersion);
        Assert.Equal(4, model[3].Tier);
        Assert.Equal(10, model[3][Elements.Fe]);
    }

    [Fact]
    public void SetCell_RejectsOutOfRangeIndex()
    {
        var model = new ChessboardModel();

        Assert.Throws<ArgumentOutOfRangeException>(() => model.SetCell(-1, new ChessboardTile(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.SetCell(16, new ChessboardTile(2)));
    }
}
