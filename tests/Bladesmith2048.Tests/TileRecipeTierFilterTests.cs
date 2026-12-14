using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.Tests;

/// <summary>
///     配方等级筛选（方案 8.2 验收）：候选池只含指定等级的行，
///     随机掷点只从该池取值，不跨等级兜底。
/// </summary>
/// <remarks>
///     真实配置 8 行的 m/s 档成分相同，无法暴露筛选错误；
///     这里用大小档成分明显不同的测试配置验证。
/// </remarks>
public class TileRecipeTierFilterTests
{
    /// <summary>大小档成分明显不同的配置：2 档 Fe10+Ti5，4 档 Fe20+Cu7。</summary>
    private static readonly ChessboardTileConfig[] DistinctConfigs =
    [
        new()
        {
            Id = "small_a", Ore = "Hematite", Tier = 2, Iron = 10,
            MustHave = "Ti", MustHaveAmount = 5, SpawnWeight = 25
        },
        new()
        {
            Id = "medium_a", Ore = "Limonite", Tier = 4, Iron = 20,
            MustHave = "Cu", MustHaveAmount = 7, SpawnWeight = 25
        }
    ];

    /// <summary>权重分界测试配置：两等级池权重和不同（2 档 25+75=100，4 档 5+15=20），行间用必带元素区分，无伴生。</summary>
    private static readonly ChessboardTileConfig[] WeightedBoundaryConfigs =
    [
        new()
        {
            Id = "weighted_small_ti", Ore = "Hematite", Tier = 2, Iron = 10,
            MustHave = "Ti", MustHaveAmount = 5, SpawnWeight = 25
        },
        new()
        {
            Id = "weighted_small_v", Ore = "Hematite", Tier = 2, Iron = 10,
            MustHave = "V", MustHaveAmount = 5, SpawnWeight = 75
        },
        new()
        {
            Id = "weighted_medium_ti", Ore = "Limonite", Tier = 4, Iron = 20,
            MustHave = "Ti", MustHaveAmount = 3, SpawnWeight = 5
        },
        new()
        {
            Id = "weighted_medium_v", Ore = "Limonite", Tier = 4, Iron = 20,
            MustHave = "V", MustHaveAmount = 3, SpawnWeight = 15
        }
    ];

    private static TileRecipeCatalog Catalog(ChessboardTileConfig[] configs) => new(configs);

    [Fact]
    public void 按等级隔离_2档永不出现4档成分()
    {
        var catalog = Catalog(DistinctConfigs);
        var random = new Random(11);

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var tile = catalog.RollTile(random, ChessboardTile.SmallTier);

            Assert.Equal(2, tile.Tier);
            Assert.Equal(10, tile[Elements.Fe]);
            Assert.Equal(5, tile[Elements.Ti]);
            Assert.Equal(0, tile[Elements.Cu]);   // 4 档的必带元素绝不出现
        }
    }

    [Fact]
    public void 按等级隔离_4档永不出现2档成分()
    {
        var catalog = Catalog(DistinctConfigs);
        var random = new Random(11);

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var tile = catalog.RollTile(random, ChessboardTile.MediumTier);

            Assert.Equal(4, tile.Tier);
            Assert.Equal(20, tile[Elements.Fe]);
            Assert.Equal(7, tile[Elements.Cu]);
            Assert.Equal(0, tile[Elements.Ti]);   // 2 档的必带元素绝不出现
        }
    }

    [Fact]
    public void 非生成等级_直接拒绝()
    {
        var catalog = Catalog(DistinctConfigs);

        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.RollTile(new Random(), 8));
        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.RollTile(new Random(), 0));
    }

    /// <summary>
    ///     池内权重分界（确定性）：两等级池的权重和刻意不同（2 档 25+75=100，4 档 5+15=20），
    ///     随机桩断言 <c>Next(maxValue)</c> 收到的正是本等级池的总权重，可捕获跨池总权重串用。
    /// </summary>
    /// <remarks>
    ///     掷点语义：累计权重划行，<c>Next = 0..累计-1</c> 命中该行。
    ///     每组测 0（首行起点）、累计-1（首行末点）、累计（次行起点）、总权重-1（次行末点）。
    /// </remarks>
    [Theory]
    [InlineData(2, 100, 0, true)]
    [InlineData(2, 100, 24, true)]  // 首行（权重 25）最后一个掷点
    [InlineData(2, 100, 25, false)] // 累计 25 之后进入第二行
    [InlineData(2, 100, 99, false)] // 总权重-1，仍是第二行
    [InlineData(4, 20, 0, true)]
    [InlineData(4, 20, 4, true)]    // 首行（权重 5）最后一个掷点
    [InlineData(4, 20, 5, false)]   // 累计 5 之后进入第二行
    [InlineData(4, 20, 19, false)]  // 总权重-1，仍是第二行
    public void 池内权重_分界点确定性命中(
        int tier, int totalWeight, int next, bool firstRow)
    {
        var catalog = Catalog(WeightedBoundaryConfigs);
        var random = new ExactTotalRandom(totalWeight, next);

        var tile = catalog.RollTile(random, tier);

        Assert.Equal(tier, tile.Tier);
        Assert.Equal(tier == ChessboardTile.SmallTier ? 10 : 20, tile[Elements.Fe]);
        // 两行仅必带元素不同：首行 Ti，第二行 V
        Assert.Equal(firstRow ? (tier == ChessboardTile.SmallTier ? 5 : 3) : 0, tile[Elements.Ti]);
        Assert.Equal(firstRow ? 0 : (tier == ChessboardTile.SmallTier ? 5 : 3), tile[Elements.V]);
    }

    [Fact]
    public void 池内权重_零权重行不参与()
    {
        var configs = new[]
        {
            DistinctConfigs[0],
            new ChessboardTileConfig
            {
                Id = "small_zero", Ore = "Hematite", Tier = 2, Iron = 99,
                MustHave = "Cr", MustHaveAmount = 9, SpawnWeight = 0
            }
        };
        var catalog = Catalog(configs);
        var random = new Random(3);

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var tile = catalog.RollTile(random, 2);
            Assert.Equal(0, tile[Elements.Cr]);
            Assert.Equal(0, tile[Elements.Fe] - 10); // 只可能是 small_a
        }
    }

    [Fact]
    public void 某等级池空_明确失败_不跨等级兜底()
    {
        var catalog = Catalog(DistinctConfigs);      // 2/4 双池
        var onlySmall = Catalog([DistinctConfigs[0]]); // 只有 2 档

        // 合法等级但该等级无配方 → 明确失败，不返回其它等级的块
        Assert.Throws<InvalidOperationException>(() => onlySmall.RollTile(new Random(), ChessboardTile.MediumTier));

        // 双池目录的 4 档照常工作
        Assert.Equal(4, catalog.RollTile(new Random(5), ChessboardTile.MediumTier).Tier);
    }

    [Fact]
    public void 空配置表_明确失败()
    {
        Assert.Throws<InvalidOperationException>(() => Catalog([]));
    }

    [Fact]
    public void 同种子同配置_相同结果()
    {
        var left = Catalog(DistinctConfigs);
        var right = Catalog(DistinctConfigs);

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var tier = attempt % 2 == 0 ? ChessboardTile.SmallTier : ChessboardTile.MediumTier;
            var first = left.RollTile(new Random(97), tier);
            var second = right.RollTile(new Random(97), tier);

            Assert.Equal(first, second);
        }
    }

    /// <summary>满盘返回 false，且不调用配方生成、不消耗随机数（方案 8.2）。</summary>
    [Fact]
    public void 满盘_返回false且不消耗随机数()
    {
        var counter = new CountingRandom(0, 0.0);
        var catalog = Catalog(DistinctConfigs);
        var cells = new ChessboardTile[16];

        for (var index = 0; index < cells.Length; index++)
            cells[index] = new ChessboardTile(2); // 铺满

        var result = ChessboardTileSpawner.TrySpawn(cells, 0.9, counter, catalog);

        Assert.False(result.Spawned);
        Assert.Equal(0, counter.Calls); // 满盘直接返回，一个随机数都不消耗
    }

    /// <summary>TwoChance 端点：1 只生成 2，0 只生成 4（方案 8.2）。</summary>
    /// <remarks>twoChance=1 时真实 NextDouble ∈ [0,1) 恒小于 1，桩取 0.5 表达「任何合法值都命中 2」。</remarks>
    [Fact]
    public void TwoChance端点()
    {
        var catalog = Catalog(DistinctConfigs);
        var alwaysTwo = new FixedRandom(0, 0.5);
        var alwaysFour = new FixedRandom(0, 0.0);

        var twoCells = new ChessboardTile[16];
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Assert.True(ChessboardTileSpawner.TrySpawn(twoCells, 1.0, alwaysTwo, catalog).Spawned);
            Assert.All(twoCells, static tile => Assert.True(tile.IsEmpty || tile.Tier == ChessboardTile.SmallTier));
        }

        var fourCells = new ChessboardTile[16];
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Assert.True(ChessboardTileSpawner.TrySpawn(fourCells, 0.0, alwaysFour, catalog).Spawned);
            Assert.All(fourCells, static tile => Assert.True(tile.IsEmpty || tile.Tier == ChessboardTile.MediumTier));
        }
    }

    /// <summary>
    ///     严格随机桩：断言每次 <c>Next(maxValue)</c> 收到的正是预期的池总权重，然后返回固定掷点。
    /// </summary>
    /// <remarks>
    ///     比 <see cref="FixedRandom" /> 严格：FixedRandom 内部 <c>next % maxValue</c> 会把错误的总权重
    ///     （如 4 档池误用 2 档池的 100）掩盖成同样的结果；这里直接断言 maxValue，总权重错配立刻失败。
    /// </remarks>
    private sealed class ExactTotalRandom(int expectedTotalWeight, int roll) : Random
    {
        public override int Next(int maxValue)
        {
            Assert.Equal(expectedTotalWeight, maxValue);
            return roll;
        }

        public override double NextDouble() => 0.0;
    }
}
