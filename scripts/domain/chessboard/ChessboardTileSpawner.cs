using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     棋盘方块生成纯领域算法：按显式传入的随机源与配方目录在空格中掷出新矿石块。
/// </summary>
/// <remarks>
///     随机消费顺序固定为：等级 → 空位 → 配方 → 伴生元素；为保证种子重放一致不得随意调换。
/// </remarks>
public static class ChessboardTileSpawner
{
    /// <summary>只读推演一次生成决策，不修改输入缓冲。</summary>
    public static ChessboardSpawnResult TryRoll(
        ReadOnlySpan<ChessboardTile> cells,
        double twoChance,
        Random random,
        TileRecipeCatalog recipes)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(recipes);

        Span<int> empties = stackalloc int[cells.Length];
        var emptyCount = 0;

        for (var index = 0; index < cells.Length; index++)
        {
            if (cells[index].IsEmpty)
            {
                empties[emptyCount++] = index;
            }
        }

        if (emptyCount == 0)
        {
            return ChessboardSpawnResult.None;
        }

        var tier = random.NextDouble() < twoChance ? ChessboardTile.SmallTier : ChessboardTile.MediumTier;
        var cellIndex = empties[random.Next(emptyCount)];
        var tile = recipes.RollTile(random, tier);
        return new ChessboardSpawnResult(true, cellIndex, tile);
    }

    /// <summary>推演并就地写入调用方工作缓冲。</summary>
    public static ChessboardSpawnResult TrySpawn(
        Span<ChessboardTile> cells,
        double twoChance,
        Random random,
        TileRecipeCatalog recipes)
    {
        var result = TryRoll(cells, twoChance, random, recipes);
        if (result.Spawned)
        {
            cells[result.CellIndex] = result.Tile;
        }

        return result;
    }
}
