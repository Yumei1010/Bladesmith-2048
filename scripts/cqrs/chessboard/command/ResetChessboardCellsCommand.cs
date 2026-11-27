using GFramework.Core.Command;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子清空棋盘格子（保留尺寸、预设与次数）。
/// </summary>
public sealed class ResetChessboardCellsCommand : AbstractAsyncCommand
{
    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.ResetCells();
        return Task.CompletedTask;
    }
}
