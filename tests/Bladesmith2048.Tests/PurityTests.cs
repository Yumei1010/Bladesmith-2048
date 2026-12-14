using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;

namespace Bladesmith2048.Tests;

/// <summary>
///     纯度测试：Fe 占总量比例，空成分约定为 0，合并随累加变化。
/// </summary>
public class PurityTests
{
    private static ChessboardTile Tile(params (Elements, int)[] amounts)
    {
        var tile = new ChessboardTile(2);
        foreach (var (element, amount) in amounts)
            tile = tile.With(element, amount);

        return tile;
    }

    [Fact]
    public void Purity_IsIronOverTotal()
    {
        var tile = Tile((Elements.Fe, 10), (Elements.Ti, 5), (Elements.C, 5));

        Assert.Equal(0.5, tile.Purity, precision: 6);
    }

    [Fact]
    public void Purity_AllIron_IsOne()
    {
        var tile = Tile((Elements.Fe, 10));

        Assert.Equal(1d, tile.Purity, precision: 6);
    }

    [Fact]
    public void Purity_NoIron_IsZero()
    {
        var tile = Tile((Elements.Ti, 5));

        Assert.Equal(0d, tile.Purity, precision: 6);
    }

    [Fact]
    public void Purity_EmptyTile_IsZeroByConvention()
    {
        Assert.Equal(0d, ChessboardTile.Empty.Purity, precision: 6);
        Assert.Equal(0d, new ChessboardTile(2).Purity, precision: 6);
    }

    [Fact]
    public void Purity_ChangesWithMergeAccumulation()
    {
        // 纯矿石：Fe10 / Ti5，纯度 2/3；两块合并 → Fe20 / Ti10，纯度不变
        var recipe = Tile((Elements.Fe, 10), (Elements.Ti, 5));

        var merged = recipe.Merge(recipe);

        Assert.Equal(2d / 3d, recipe.Purity, precision: 6);
        Assert.Equal(2d / 3d, merged.Purity, precision: 6);

        // 混入不含铁的成分会稀释纯度
        var diluted = merged.With(Elements.C, 30);

        Assert.Equal(20d / 60d, diluted.Purity, precision: 6);
    }
}
