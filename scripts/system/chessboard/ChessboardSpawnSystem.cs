using Bladesmith2048.scripts.framework.random;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘生成系统：按配方表在空格里掷一块新矿石，结果写回传入的整盘块。
/// </summary>
/// <remarks>
///     随机源来自 <see cref="GameRandom" /> Utility（每次调用取最新引用，Reseed 立即生效），
///     块成分来自 <see cref="TileRecipeCatalog" /> Utility（直接掷得整块），因此本系统不引用任何其它系统；
///     它也不碰模型，落库由调用方的写命令完成。随机消费顺序固定：
///     等级 → 空位 → 配方 → 伴生（逐元素），复现一局前不要调整。
/// </remarks>
public sealed class ChessboardSpawnSystem : AbstractSystem
{
    private TileRecipeCatalog _recipes = null!;

    /// <inheritdoc />
    protected override void OnInit() => _recipes = this.GetUtility<TileRecipeCatalog>()!;

    /// <summary>测试装配用：等价于 <see cref="OnInit" /> 里从容器取依赖。</summary>
    internal void UseDependencies(Random random, TileRecipeCatalog recipes)
    {
        _testRandom = random;
        _recipes = recipes;
    }

    /// <summary>随机源：每次取最新引用，保证 <see cref="GameRandom.Reseed" /> 立即生效。</summary>
    private Random? _testRandom;

    private Random Random => _testRandom ?? this.GetUtility<GameRandom>()!.Random;

    /// <summary>
    ///     随机挑一个空格放一块新矿石。
    /// </summary>
    /// <param name="cells">整盘块（调用方传入副本），会就地更新。</param>
    /// <param name="twoChance">生成小块（等级 2）的概率，其余情况为等级 4。</param>
    /// <returns>放成功返回 true；棋盘已满返回 false。</returns>
    public bool TrySpawn(Span<ChessboardTile> cells, double twoChance)
    {
        // 先收集空格下标再随机挑一个：空格通常很少，比反复重试稳定且不会抖
        Span<int> empties = stackalloc int[cells.Length];
        var emptyCount = 0;

        for (var index = 0; index < cells.Length; index++)
            if (cells[index].IsEmpty)
                empties[emptyCount++] = index;

        if (emptyCount == 0)
            return false;

        // 2 = 小块、4 = 中块（8 及以上只由合并产出）
        var random = Random;
        var tier = random.NextDouble() < twoChance ? ChessboardTile.SmallTier : ChessboardTile.MediumTier;
        cells[empties[random.Next(emptyCount)]] = _recipes.RollTile(random, tier);
        return true;
    }
}
