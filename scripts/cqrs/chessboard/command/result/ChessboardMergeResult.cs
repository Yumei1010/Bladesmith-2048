using System.Collections.Immutable;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command.result;

public sealed record ChessboardMergeResult(bool Moved, ImmutableArray<ChessboardTileMovement> Movements);
