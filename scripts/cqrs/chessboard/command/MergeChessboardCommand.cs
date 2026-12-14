using System.Collections.Immutable;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.command.result;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     可组合合并操作：读盘 → 调用纯领域几何与合并算法 → 有变化才原子写回整盘。
/// </summary>
public sealed class MergeChessboardCommand(MoveChessboardCommandInput input)
    : AbstractAsyncCommand<MoveChessboardCommandInput, ChessboardMergeResult>(input), ITraceSummaryProvider
{
    private readonly MoveChessboardCommandInput _input = input;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["direction"] = _input.Direction.ToString() };

    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result)
    {
        if (result is not ChessboardMergeResult merge)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["moved"] = merge.Moved,
            ["movementCount"] = merge.Movements.Length
        };
    }

    protected override async Task<ChessboardMergeResult> OnExecuteAsync(MoveChessboardCommandInput input)
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var cells = state.Tiles.ToArray();

        var lines = ChessboardGeometry.Lines(state.Rows, state.Cols, input.Direction);
        var movements = new List<ChessboardTileMovement>();
        var moved = ChessboardMerger.Move(cells, lines, movements);
        if (moved)
        {
            await this.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells }).ConfigureAwait(false);
        }

        return new ChessboardMergeResult(moved, movements.ToImmutableArray());
    }
}
