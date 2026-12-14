using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.framework.random;

namespace Bladesmith2048.Tests;

/// <summary>
///     固定种子完整棋盘基线：锁定「等级 + 逐元素含量」的生成结果。
/// </summary>
/// <remarks>
///     与 SeedSystemTests 的两局自对比互补：这里硬编码期望值，
///     防止行为同时改变时自对比仍然通过。随机消费顺序固定为
///     等级 → 空位 → 配方 → 伴生；改变顺序或数值都会在这里显式失败。
///     录制说明：基线录制于 Tile 统一构造改造前，阶段一/二保持不变。
///     阶段三（配方按等级筛选）改变了随机掷点（Next(200) → Next(100)），但真实配置
///     8 行的 m/s 档成分字段相同，因此**成分快照不变**——本基线得以保持。
///     若将来配方行按档位配置不同成分，本基线需要重新录制并注明行为变化。
/// </remarks>
public class GoldenBoardBaselineTests
{
    [Theory]
    [InlineData(2048)]
    [InlineData(7)]
    [InlineData(42)]
    public void 固定种子_两次生成的完整棋盘与基线一致(int seed)
    {
        var snapshot = SnapshotOf(seed);

        Assert.Equal(Expected(seed), snapshot);
    }

    /// <summary>固定种子开一局（两次生成）的完整棋盘快照：每格「等级:9 元素含量」。</summary>
    private static string SnapshotOf(int seed)
    {
        var seedSystem = new GameRandom();
        seedSystem.Reseed(seed);

        var catalog = Boards.CreateRecipeCatalog();
        var cells = new ChessboardTile[16];
        Boards.TrySpawn(cells, ChessboardProfile.Classic4Endless.TwoChance, seedSystem.Random, catalog);
        Boards.TrySpawn(cells, ChessboardProfile.Classic4Endless.TwoChance, seedSystem.Random, catalog);

        return string.Join(" | ", cells.Select(tile =>
        {
            var amounts = string.Join(",", Enum.GetValues<Elements>().Select(e => tile[e]));
            return $"{tile.Tier}:{amounts}";
        }));
    }

    /// <summary>基线数据（录制于 113004f 之后的 Tile 统一构造改造前，等价旧行为）。</summary>
    private static string Expected(int seed) => seed switch
    {
        2048 => "0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 2:10,0,0,5,0,0,1,1,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 2:10,0,0,0,5,2,0,0,2 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0",
        7 => "2:10,0,0,5,0,0,2,2,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 2:10,0,5,0,0,1,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0",
        42 => "0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 2:10,5,0,0,0,0,1,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 2:10,0,5,0,0,2,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0 | 0:0,0,0,0,0,0,0,0,0",
        _ => throw new ArgumentOutOfRangeException(nameof(seed))
    };
}
