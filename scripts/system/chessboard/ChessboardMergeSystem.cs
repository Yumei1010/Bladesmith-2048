using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘合并系统：把一次移动解释成「逐线挤压 + 同值合并」。
/// </summary>
/// <remarks>
///     合并判定只看等级：同等级即可合并，跨矿种同样合法（设计口径——
///     矿种只影响块的外观与生成成分，是隐藏属性，不向玩家显式展示，
///     合并产物不再是某种具体的矿）。
/// </remarks>
/// <remarks>
///     只做一件事：拿一组线，把传入的格子挤压合并。方向怎么映射成线、结果怎么落库都由调用方决定，
///     所以本系统既不碰模型也不依赖其他系统。
/// </remarks>
public sealed class ChessboardMergeSystem : AbstractSystem
{
    /// <inheritdoc />
    protected override void OnInit()
    {
    }

    /// <summary>
    ///     按给定线表合并整盘。
    /// </summary>
    /// <param name="cells">整盘块（调用方传入副本），会就地更新。</param>
    /// <param name="lines">线表：每条线从该方向的尽头出发、由近到远排列。</param>
    /// <returns>有没有方块动过；没有方块能动时返回 false。</returns>
    public bool Move(Span<ChessboardTile> cells, int[][] lines,
        ICollection<ChessboardTileMovement>? movements = null)
    {
        var moved = false;

        foreach (var line in lines)
            moved |= MergeLine(cells, line, movements);

        return moved;
    }

    /// <summary>
    ///     就地挤压并合并一条线：方块依次写回靠前的格子，遇到同值就翻倍合进上一格。
    /// </summary>
    /// <remarks>
    ///     写位置永远落在读位置之前（<c>write &lt;= 已读格数</c>），所以可以直接在原数组上覆盖，
    ///     不需要额外缓冲。<c>merged</c> 保证一块方块一回合只合并一次：
    ///     <c>[4,4,8]</c> 会变成 <c>[8,8]</c>，不会连锁成 16。
    /// </remarks>
    /// <param name="cells">整个棋盘的格子缓冲区，会就地更新。</param>
    /// <param name="line">一条线上的格子下标，从该方向的尽头由近到远排列。</param>
    /// <returns>这条线上有没有方块动过。</returns>
    public bool MergeLine(Span<ChessboardTile> cells, ReadOnlySpan<int> line,
        ICollection<ChessboardTileMovement>? movements = null)
    {
        var write = 0;                 // 下一个可写的格子
        var lastTile = ChessboardTile.Empty;  // 上一格最终的块
        var lastIndex = -1;            // 上一格的格子下标
        var merged = false;            // 上一格这一回合已经合并过
        var moved = false;

        foreach (var index in line)
        {
            var tile = cells[index];
            if (tile.IsEmpty)
                continue;

            if (!merged && !lastTile.IsEmpty && tile.Tier == lastTile.Tier)
            {
                // 和上一格同等级：合并写回上一格（元素含量相加），自己消失
                lastTile = lastTile.Merge(tile);
                cells[lastIndex] = lastTile;
                movements?.Add(new ChessboardTileMovement(index, lastIndex, MergesIntoTarget: true));

                merged = true;
                moved = true;
                continue;
            }

            var target = line[write++];
            cells[target] = tile;
            movements?.Add(new ChessboardTileMovement(index, target, MergesIntoTarget: false));

            lastTile = tile;
            lastIndex = target;
            merged = false;
            moved |= target != index;
        }

        // 尾巴上的格子清空
        while (write < line.Length)
        {
            var index = line[write++];
            if (cells[index].IsEmpty)
                continue;

            cells[index] = ChessboardTile.Empty;
            moved = true;
        }

        return moved;
    }
}
