using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.framework.random;


namespace Bladesmith2048.Tests;

/// <summary>
///     种子系统测试：同种子下生成序列可复现，reseed 后重开一局得到相同的盘。
/// </summary>
public class SeedSystemTests
{
    [Fact]
    public void Reseed_MakesSpawnSequenceReproducible()
    {
        var first = PlayRound(2048);
        var second = PlayRound(2048);

        // 同种子 + 相同消费顺序 → 两局的初始盘完全一致（逐格逐元素，不只比总量）
        Assert.Equal(
            first.Cells.ToArray().Select(Snapshot),
            second.Cells.ToArray().Select(Snapshot));
    }

    /// <summary>单格快照：等级 + 逐元素含量（元素级回归，防总量相同成分漂移）。</summary>
    private static string Snapshot(ChessboardTile tile) =>
        $"{tile.Tier}:" + string.Join(",", Enum.GetValues<Elements>().Select(e => tile[e]));

    /// <summary>用指定种子开一局（两次生成），返回初始盘。</summary>
    private static ChessboardModel PlayRound(int seed)
    {
        var seedSystem = new GameRandom();
        seedSystem.Reseed(seed);

        var catalog = Boards.CreateRecipeCatalog();
        var cells = new ChessboardTile[16];
        Boards.TrySpawn(cells, ChessboardProfile.Classic4Endless.TwoChance, seedSystem.Random, catalog);
        Boards.TrySpawn(cells, ChessboardProfile.Classic4Endless.TwoChance, seedSystem.Random, catalog);

        var model = new ChessboardModel();
        model.SetCells(cells);
        return model;
    }

    [Fact]
    public void UseShared_GoesBackToUnpredictable()
    {
        var seedSystem = new GameRandom();
        seedSystem.Reseed(1);
        seedSystem.UseShared();

        Assert.Equal(Random.Shared, seedSystem.Random);
    }

    [Fact]
    public void Reseed_ProducesDifferentSequenceFromOtherSeed()
    {
        var left = new GameRandom();
        left.Reseed(1);

        var right = new GameRandom();
        right.Reseed(2);

        // 大量取点，两个种子几乎不可能全程一致
        var differences = Enumerable.Range(0, 64).Count(_ => left.Random.Next(1024) != right.Random.Next(1024));

        Assert.True(differences > 0, "不同种子 64 次取点全部一致，随机源可能没有生效");
    }
}
