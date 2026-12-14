using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     方块生成决策结果：携带是否成功、目标格子下标与生成方块事实，供单格写入与确定性 Trace 复现使用。
/// </summary>
public readonly record struct ChessboardSpawnResult(bool Spawned, int CellIndex, ChessboardTile Tile)
{
    public static ChessboardSpawnResult None => new(false, -1, ChessboardTile.Empty);
}
