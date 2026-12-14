using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;

namespace Bladesmith2048.Tests;

/// <summary>
///     阶段二补充：方向集合防护、初值语义与完整有效性校验（方案 7.x 验收）。
/// </summary>
public class ChessboardProfileGuardTests
{
    [Fact]
    public void 方向集合_原始列表被外部修改_预设不变()
    {
        var directions = new List<MoveDirection>
        {
            MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right
        };
        var profile = new ChessboardProfile("guard", 4, 4) { Directions = directions };

        // 外部在创建后修改原列表，预设不应跟着变
        directions[0] = MoveDirection.LeftUp;

        Assert.True(profile.Allows(MoveDirection.Up));
        Assert.False(profile.Allows(MoveDirection.LeftUp));
        Assert.True(profile.IsFourWay);
    }

    [Fact]
    public void 方向集合_同一源数组赋给两个预设_互不影响()
    {
        MoveDirection[] source = [MoveDirection.Up];
        var first = ChessboardProfile.Classic4Endless with { Directions = source };
        var second = ChessboardProfile.Classic4Endless with { Directions = source };

        // 创建后修改共享的源数组，两个预设都不应跟着变
        source[0] = MoveDirection.LeftUp;

        Assert.True(first.Allows(MoveDirection.Up));
        Assert.False(first.Allows(MoveDirection.LeftUp));
        Assert.True(second.Allows(MoveDirection.Up));
        Assert.False(second.Allows(MoveDirection.LeftUp));

        // 内置预设也未受影响
        Assert.True(ChessboardProfile.Classic4Endless.Allows(MoveDirection.Up));
        Assert.True(ChessboardProfile.Classic4Endless.Allows(MoveDirection.Down));
    }

    [Fact]
    public void 方向集合_无法向下转换取回可写数组()
    {
        var profile = ChessboardProfile.Classic4Endless;

        Assert.Null(profile.Directions as MoveDirection[]);
        Assert.Null(profile.Directions as List<MoveDirection>);
        Assert.Null(profile.Directions as System.Collections.ObjectModel.ReadOnlyCollection<MoveDirection>);
    }

    [Fact]
    public void 方向集合_为空_抛出()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ChessboardProfile("blank", 4, 4) { Directions = (IReadOnlyList<MoveDirection>)null! });
    }

    [Fact]
    public void 初始次数_语义保持()
    {
        Assert.True(ChessboardProfile.Classic4Endless.IsUnlimited);
        Assert.Equal(-1, ChessboardProfile.Classic4Endless.InitialMoves);
        Assert.Equal(100, ChessboardProfile.Classic4Limited100.InitialMoves);
        Assert.False(ChessboardProfile.Classic4Limited100.IsUnlimited);

        var zero = ChessboardProfile.Classic4Limited100 with { InitialMoves = 0 };
        Assert.False(zero.IsUnlimited); // 0 = 没有可用次数，不是不限
    }

    [Fact]
    public void Validate_TwoChance非有限数_拒绝()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => (ChessboardProfile.Classic4Endless with { TwoChance = double.NaN }).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(
            () => (ChessboardProfile.Classic4Endless with { TwoChance = double.PositiveInfinity }).Validate());
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void Validate_TwoChance越界_拒绝(double chance)
    {
        var profile = ChessboardProfile.Classic4Endless with { TwoChance = chance };

        Assert.Throws<ArgumentOutOfRangeException>(profile.Validate);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(0.9)]
    public void Validate_TwoChance含端点_接受(double chance)
    {
        (ChessboardProfile.Classic4Endless with { TwoChance = chance }).Validate();
    }

    [Fact]
    public void Validate_方向为空_拒绝()
    {
        var profile = ChessboardProfile.Classic4Endless with { Directions = [] };

        Assert.Throws<ArgumentException>(profile.Validate);
    }

    [Fact]
    public void Validate_方向重复_拒绝()
    {
        var profile = ChessboardProfile.Classic4Endless with
        {
            Directions = new[] { MoveDirection.Up, MoveDirection.Up }
        };

        Assert.Throws<ArgumentException>(profile.Validate);
    }

    [Fact]
    public void Validate_Id空白_拒绝()
    {
        var profile = ChessboardProfile.Classic4Endless with { Id = " " };

        Assert.Throws<ArgumentException>(profile.Validate);
    }

    [Fact]
    public void 内置清单_无法向下转换取回可写列表()
    {
        // ImmutableArray 是值类型：`as 数组/List` 直接编译拒绝（CS0039），类型系统层面防改；
        // 运行时再通过装箱确认取不到任何可写列表实现
        object boxed = ChessboardProfile.All;
        Assert.Null(boxed as List<ChessboardProfile>);
        Assert.Null(boxed as ChessboardProfile[]);
        Assert.Null(boxed as System.Collections.ObjectModel.ReadOnlyCollection<ChessboardProfile>);
        Assert.Equal(3, ChessboardProfile.All.Length);
    }

    [Fact]
    public void 相等_方向内容一致即相等_与列表身份无关()
    {
        var left = ChessboardProfile.Classic4Endless;
        var right = ChessboardProfile.Classic4Endless with { };

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());

        var different = right with { Directions = ChessboardProfile.EightWay };
        Assert.NotEqual(left, different);
    }
}
