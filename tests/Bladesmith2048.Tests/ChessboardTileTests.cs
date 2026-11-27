using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     方块值对象测试：成分承载与累加、批量装配不变量、空格不变量、复制隔离、相等与哈希、合并保留。
/// </summary>
public class ChessboardTileTests
{
    [Fact]
    public void 构造_按等级建无成分块()
    {
        var tile = new ChessboardTile(2);

        Assert.Equal(2, tile.Tier);
        Assert.Equal(0, tile.Total);
        Assert.True(tile.HasNoElements);
        Assert.Equal(0, tile[Elements.Ti]);
    }

    [Fact]
    public void 构造_负等级_抛出()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChessboardTile(-1));
    }

    [Fact]
    public void FromAmounts_等级0任意单元素正含量_拒绝()
    {
        var count = Enum.GetValues<Elements>().Length;

        foreach (var element in Enum.GetValues<Elements>())
        {
            var amounts = new int[count];
            amounts[(int)element] = 1;

            var error = Assert.Throws<ArgumentException>(() => ChessboardTile.FromAmounts(0, amounts));

            Assert.Equal("amounts", error.ParamName);
        }
    }

    [Fact]
    public void FromAmounts_等级0全零_等于默认空格且哈希相同()
    {
        var tile = ChessboardTile.FromAmounts(0, new int[Enum.GetValues<Elements>().Length]);

        Assert.True(tile.IsEmpty);
        Assert.True(tile.HasNoElements);
        Assert.Equal(0, tile.Total);
        Assert.Equal(default, tile);
        Assert.Equal(default(ChessboardTile).GetHashCode(), tile.GetHashCode());
    }

    [Fact]
    public void FromAmounts_非空全零_等于同等级无成分块()
    {
        var tile = ChessboardTile.FromAmounts(2, new int[Enum.GetValues<Elements>().Length]);

        Assert.Equal(new ChessboardTile(2), tile);
        Assert.True(tile.HasNoElements);
        Assert.Equal(new ChessboardTile(2).GetHashCode(), tile.GetHashCode());
    }

    [Fact]
    public void FromAmounts_复制输入_修改输入不影响方块()
    {
        var count = Enum.GetValues<Elements>().Length;
        var amounts = new int[count];
        amounts[(int)Elements.Fe] = 10;
        amounts[(int)Elements.Ti] = 3;
        var expected = (int[])amounts.Clone();

        var tile = ChessboardTile.FromAmounts(2, amounts);

        foreach (var element in Enum.GetValues<Elements>())
            Assert.Equal(expected[(int)element], tile[element]);

        amounts[(int)Elements.Fe] = 99;
        amounts[(int)Elements.Ti] = 0;

        Assert.Equal(10, tile[Elements.Fe]);
        Assert.Equal(3, tile[Elements.Ti]);
        Assert.Equal(13, tile.Total);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void FromAmounts_负等级_拒绝(int tier)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ChessboardTile.FromAmounts(tier, new int[Enum.GetValues<Elements>().Length]));
    }

    [Fact]
    public void FromAmounts_含量表长度不符_拒绝()
    {
        var count = Enum.GetValues<Elements>().Length;

        Assert.Throws<ArgumentException>(() => ChessboardTile.FromAmounts(2, new int[count - 1]));
        Assert.Throws<ArgumentException>(() => ChessboardTile.FromAmounts(2, new int[count + 1]));
        Assert.Throws<ArgumentException>(() => ChessboardTile.FromAmounts(2, ReadOnlySpan<int>.Empty));
    }

    [Fact]
    public void FromAmounts_负含量_拒绝()
    {
        var count = Enum.GetValues<Elements>().Length;

        foreach (var element in Enum.GetValues<Elements>())
        {
            var amounts = new int[count];
            amounts[(int)element] = -1;

            // 负含量校验先于空格成分校验
            Assert.Throws<ArgumentOutOfRangeException>(() => ChessboardTile.FromAmounts(2, amounts));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChessboardTile.FromAmounts(0, amounts));
        }
    }

    [Fact]
    public void With_逐元素承载()
    {
        var tile = new ChessboardTile(2)
            .With(Elements.Ti, 2)
            .With(Elements.C, 1);

        Assert.Equal(2, tile[Elements.Ti]);
        Assert.Equal(1, tile[Elements.C]);
        Assert.Equal(0, tile[Elements.S]);
        Assert.Equal(3, tile.Total);
        Assert.False(tile.HasNoElements);
    }

    [Fact]
    public void With_不改原值()
    {
        var origin = new ChessboardTile(2).With(Elements.Ti, 1);

        var changed = origin.With(Elements.Ti, 5);

        Assert.Equal(1, origin[Elements.Ti]);
        Assert.Equal(5, changed[Elements.Ti]);
    }

    [Fact]
    public void With_负含量_抛出()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ChessboardTile(2).With(Elements.Fe, -1));
    }

    [Fact]
    public void With_写零_其余元素保留()
    {
        var tile = new ChessboardTile(2)
            .With(Elements.Cr, 2)
            .With(Elements.Cr, 0)
            .With(Elements.Ti, 1);

        Assert.Equal(0, tile[Elements.Cr]);
        Assert.Equal(1, tile[Elements.Ti]);
    }

    [Fact]
    public void With_写零_全零时归一为无成分()
    {
        var tile = new ChessboardTile(2).With(Elements.Cr, 2).With(Elements.Cr, 0);

        // 归一化：全零成分 = 无成分（Total 0、HasNoElements true）
        Assert.True(tile.HasNoElements);
        Assert.Equal(0, tile.Total);
    }

    [Fact]
    public void 空格不变量_空格写正成分_抛出()
    {
        Assert.Throws<InvalidOperationException>(
            () => ChessboardTile.Empty.With(Elements.Fe, 10));
        Assert.Throws<InvalidOperationException>(
            () => new ChessboardTile(0).With(Elements.Fe, 10));
    }

    [Fact]
    public void 空格不变量_空格写零_仍是空格()
    {
        var tile = ChessboardTile.Empty.With(Elements.Fe, 0);

        Assert.True(tile.IsEmpty);
        Assert.Equal(ChessboardTile.Empty, tile);
    }

    [Fact]
    public void 空格不变量_空格合并_抛出()
    {
        var tile = new ChessboardTile(2).With(Elements.Fe, 10);

        Assert.Throws<ArgumentException>(() => ChessboardTile.Empty.Merge(tile));
        Assert.Throws<ArgumentException>(() => tile.Merge(ChessboardTile.Empty));
        Assert.Throws<ArgumentException>(() => ChessboardTile.Empty.Merge(ChessboardTile.Empty));
    }

    [Fact]
    public void 值语义_默认空格_显式空格_无成分非空块_各自相等()
    {
        Assert.Equal(default, ChessboardTile.Empty);
        Assert.Equal(default, new ChessboardTile(0));
        Assert.Equal(new ChessboardTile(2), new ChessboardTile(2));
        Assert.NotEqual(new ChessboardTile(2), new ChessboardTile(4));
        Assert.NotEqual(new ChessboardTile(2), new ChessboardTile(2).With(Elements.Fe, 1));
    }

    [Fact]
    public void 值语义_相等对象_哈希一致()
    {
        var empty1 = ChessboardTile.Empty;
        var empty2 = new ChessboardTile(0);
        var bare = new ChessboardTile(2);
        var built = new ChessboardTile(2).With(Elements.Fe, 0);

        // 归一化后零成分与无缓冲哈希路径一致
        Assert.Equal(empty1.GetHashCode(), empty2.GetHashCode());
        Assert.Equal(bare.GetHashCode(), built.GetHashCode());

        var left = new ChessboardTile(2).With(Elements.Ni, 1);
        var right = new ChessboardTile(2).With(Elements.Ni, 1);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void 合并_等级翻倍并保留双方成分()
    {
        var left = new ChessboardTile(2).With(Elements.Ti, 2);
        var right = new ChessboardTile(2).With(Elements.C, 1);

        var merged = left.Merge(right);

        Assert.Equal(4, merged.Tier);
        Assert.Equal(2, merged[Elements.Ti]);
        Assert.Equal(1, merged[Elements.C]);
    }

    [Fact]
    public void 合并_无成分块也能合并()
    {
        var merged = new ChessboardTile(2).Merge(new ChessboardTile(2).With(Elements.Fe, 10));

        Assert.Equal(4, merged.Tier);
        Assert.Equal(10, merged[Elements.Fe]);
    }

    [Fact]
    public void 合并_不同等级_抛出()
    {
        var low = new ChessboardTile(2).With(Elements.Fe, 10);
        var high = new ChessboardTile(8).With(Elements.Fe, 10);

        Assert.Throws<ArgumentException>(() => low.Merge(high));
    }

    [Fact]
    public void MergeLine_保留双方成分并清空被并格()
    {
        var merge = new ChessboardMergeSystem();
        var cells = new[]
        {
            new ChessboardTile(2).With(Elements.Ti, 1).With(Elements.Mn, 2),
            new ChessboardTile(2).With(Elements.C, 3),
            ChessboardTile.Empty,
            ChessboardTile.Empty
        };
        Span<int> line = [0, 1, 2, 3];

        var moved = merge.MergeLine(cells, line);

        Assert.True(moved);
        Assert.Equal(4, cells[0].Tier);
        Assert.Equal(1, cells[0][Elements.Ti]);
        Assert.Equal(2, cells[0][Elements.Mn]);
        Assert.Equal(3, cells[0][Elements.C]);
        Assert.True(cells[1].IsEmpty);
    }

    [Fact]
    public void 文本输出_列出等级与在场元素()
    {
        var tile = new ChessboardTile(2).With(Elements.Ti, 1).With(Elements.C, 2);

        Assert.Equal("tier:2, Ti:1, C:2", tile.ToString());
        Assert.Equal("2", new ChessboardTile(2).ToString());
        Assert.Equal("empty", ChessboardTile.Empty.ToString());
    }
}
