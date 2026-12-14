using Bladesmith2048.scripts.data.chessboard;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.enums.tile;
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.Tests;

/// <summary>
///     块配方配置测试：YAML 是配方的唯一真相源，直接从 resource 加载验证。
/// </summary>
public class TileRecipeConfigTests
{
    [Fact]
    public void 加载_全部矿石配方_四矿两档()
    {
        var table = Registry().GetChessboardTileTable();

        Assert.Equal(8, table.Count);
        Assert.Contains(table.All(), static config => string.Equals(config.Id, "ore_hematite_s", StringComparison.Ordinal));
        Assert.Contains(table.All(), static config => string.Equals(config.Id, "ore_hematite_m", StringComparison.Ordinal));
        Assert.Contains(table.All(), static config => string.Equals(config.Id, "ore_magnetite_s", StringComparison.Ordinal));
        Assert.Contains(table.All(), static config => string.Equals(config.Id, "ore_limonite_m", StringComparison.Ordinal));
        Assert.Contains(table.All(), static config => string.Equals(config.Id, "ore_nickeliferous_iron_m", StringComparison.Ordinal));
    }

    [Fact]
    public void 字段解析_赤铁矿中档()
    {
        var config = Registry().GetChessboardTileTable().Get("ore_hematite_m");

        Assert.Equal("Hematite", config.Ore);
        Assert.Equal(4, config.Tier);
        Assert.Equal(10, config.Iron);
        Assert.Equal("Ti", config.MustHave);
        Assert.Equal(5, config.MustHaveAmount);
        Assert.Equal("Mn,C", config.Companions);
        Assert.Equal(2, config.CompanionMax);
        Assert.Equal(25, config.SpawnWeight);
    }

    [Fact]
    public void RollTile_配方不变量成立()
    {
        // 任意配方掷出的块：Fe10、恰一种必带元素 5、每种伴生 0..2、其余元素为 0
        var catalog = new TileRecipeCatalog(Registry());
        var random = new Random(2048);

        for (var attempt = 0; attempt < 64; attempt++)
        {
            var tile = catalog.RollTile(random, 2);

            Assert.Equal(2, tile.Tier);
            Assert.Equal(10, tile[Elements.Fe]);

            var mustHave = new[] { Elements.Ti, Elements.V, Elements.Cu, Elements.Ni }
                .Count(element => tile[element] == 5);
            Assert.Equal(1, mustHave);

            foreach (var companion in new[] { Elements.Mn, Elements.Cr, Elements.S })
                Assert.InRange(tile[companion], 0, 2);

            // 碳既是伴生也可能不在：只要不出现在必带位即可（其余必带元素必须为 0）
            var absent = new[] { Elements.Ti, Elements.V, Elements.Cu, Elements.Ni }
                .Count(element => tile[element] == 0);
            Assert.Equal(3, absent);
        }
    }

    [Fact]
    public void RollTile_同种子可复现_四种矿都可能被掷到()
    {
        var catalog = new TileRecipeCatalog(Registry());

        // 同种子 → 相同序列
        var left = new Random(7);
        var right = new Random(7);
        for (var attempt = 0; attempt < 32; attempt++)
            Assert.Equal(catalog.RollTile(left, 2), catalog.RollTile(right, 2));

        // 权重均等 25×8 → 四种矿都可能被掷到（共享一个 random 实例走序列）
        var shared = new Random(11);
        var ores = Enumerable.Range(0, 256)
            .Select(_ => OreOf(shared))
            .Distinct()
            .ToArray();

        Assert.Equal(4, ores.Length);
    }

    /// <summary>从掷出的块的必带元素反推矿种（成分是块的属性，矿种本身不对外暴露）。</summary>
    private static Ores OreOf(Random random)
    {
        var tile = new TileRecipeCatalog(Registry()).RollTile(random, 2);

        if (tile[Elements.Ti] == 5) return Ores.Hematite;
        if (tile[Elements.V] == 5) return Ores.Magnetite;
        if (tile[Elements.Cu] == 5) return Ores.Limonite;
        if (tile[Elements.Ni] == 5) return Ores.NickeliferousIron;

        throw new InvalidOperationException($"Unrecognized composition: {tile}");
    }

    /// <summary>从 resource 真实配置加载注册表。</summary>
    private static ConfigRegistry Registry()
    {
        var root = Path.Combine(FindRepoRoot(), "resource");
        var registry = new ConfigRegistry();
        var loader = new YamlConfigLoader(root)
            .RegisterTable<string, ChessboardTileConfig>(
                ChessboardTileConfigBindings.Metadata.TableName,
                ChessboardTileConfigBindings.Metadata.ConfigRelativePath,
                ChessboardTileConfigBindings.Metadata.SchemaRelativePath,
                static config => config.Id,
                StringComparer.Ordinal);

        loader.LoadAsync(registry).GetAwaiter().GetResult();
        return registry;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is { Parent: not null })
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "resource", "schemas")))
                return dir.FullName;

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("resource/schemas 目录未找到（仓库根）");
    }
}
