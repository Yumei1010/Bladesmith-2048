using GFramework.Core.Command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.command.result;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子合并一次：读盘 → 取线表 → 合并 → 有变化才写回整盘。
/// </summary>
/// <remarks>
///     返回本次移动的事实回执，事件仍由业务系统发送。
/// </remarks>
public sealed class MergeChessboardCommand(MoveCommandInput input)
    : AbstractAsyncCommand<MoveCommandInput, ChessboardMergeResult>(input)
{
    protected override async Task<ChessboardMergeResult> OnExecuteAsync(MoveCommandInput input)
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var cells = state.Tiles.ToArray();

        var lines = this.GetSystem<ChessboardGeometrySystem>()!
            .Lines(state.Rows, state.Cols, input.Direction);

        var movements = new List<ChessboardTileMovement>();
        var moved = this.GetSystem<ChessboardMergeSystem>()!.Move(cells, lines, movements);
        if (moved)
            await this.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells }).ConfigureAwait(false);

        return new ChessboardMergeResult(moved, movements.AsReadOnly());
    }
}
