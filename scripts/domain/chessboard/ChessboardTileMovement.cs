namespace Bladesmith2048.scripts.domain.chessboard;

// 一块原有方块的去向；合入目标的方块在本轮结束后消失。
public readonly record struct ChessboardTileMovement(int SourceIndex, int TargetIndex, bool MergesIntoTarget);
