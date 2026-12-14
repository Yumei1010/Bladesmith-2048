using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子写入整盘格子；只写格子，不动预设与次数。
/// </summary>
public sealed class SetChessboardCellsCommand : AbstractAsyncCommand
{
    /// <summary>新整盘块，行优先，长度必须等于当前棋盘的格子数。</summary>
    public required ChessboardTile[] Cells { get; set; }

    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.SetCells(Cells);
        return Task.CompletedTask;
    }
}
