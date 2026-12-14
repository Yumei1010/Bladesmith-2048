using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;

namespace Bladesmith2048.Tests;

/// <summary>
///     规则预设测试：内置清单、方向判定、坐标换算与合法尺寸。
/// </summary>
public class ChessboardProfileTests
{
    [Fact]
    public void Classic4_AllowsOnlyOrthogonal()
    {
        var profile = ChessboardProfile.Classic4Endless;

        Assert.True(profile.Allows(MoveDirection.Up));
        Assert.True(profile.Allows(MoveDirection.Down));
        Assert.True(profile.Allows(MoveDirection.Left));
        Assert.True(profile.Allows(MoveDirection.Right));

        Assert.False(profile.Allows(MoveDirection.LeftUp));
        Assert.False(profile.Allows(MoveDirection.LeftDown));
        Assert.False(profile.Allows(MoveDirection.RightUp));
        Assert.False(profile.Allows(MoveDirection.RightDown));

        Assert.True(profile.IsFourWay);
        Assert.False(profile.IsEightWay);
    }

    [Fact]
    public void EightWay_AllowsEveryDirection()
    {
        var profile = ChessboardProfile.EightWayEndless;

        Assert.All(Enum.GetValues<MoveDirection>(), direction => Assert.True(profile.Allows(direction)));
        Assert.True(profile.IsEightWay);
        Assert.False(profile.IsFourWay);
    }

    [Fact]
    public void Presets_HaveUniqueIds()
    {
        var ids = ChessboardProfile.All.Select(static profile => profile.Id).ToArray();

        Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("classic4_endless", ids);
        Assert.Contains("classic4_100", ids);
        Assert.Contains("eight_way_endless", ids);
    }

    [Fact]
    public void Find_ReturnsPresetById()
    {
        Assert.Same(ChessboardProfile.Classic4Limited100, ChessboardProfile.Find("classic4_100"));
    }

    [Fact]
    public void Find_ThrowsOnUnknownId()
    {
        Assert.Throws<ArgumentException>(() => ChessboardProfile.Find("nope"));
    }

    [Fact]
    public void CellCountAndIndex_UseColumnStride()
    {
        var profile = ChessboardProfile.Classic4Endless with { Rows = 4, Cols = 5 };

        Assert.Equal(20, profile.CellCount);
        Assert.Equal(0, profile.Index(0, 0));
        Assert.Equal(4, profile.Index(0, 4));
        Assert.Equal(5, profile.Index(1, 0));
        Assert.Equal(19, profile.Index(3, 4));
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 1)]
    [InlineData(0, 0)]
    [InlineData(4, 17)]
    public void Validate_RejectsUnsupportedEdge(int rows, int cols)
    {
        var profile = ChessboardProfile.Classic4Endless with { Rows = rows, Cols = cols };

        Assert.Throws<ArgumentOutOfRangeException>(profile.Validate);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(4, 5)]
    [InlineData(16, 16)]
    public void Validate_AcceptsSupportedEdge(int rows, int cols)
    {
        (ChessboardProfile.Classic4Endless with { Rows = rows, Cols = cols }).Validate();
    }
}
