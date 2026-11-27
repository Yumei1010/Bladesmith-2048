using GFramework.Core.Command;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子消耗一次移动（不限次数或已为 0 时不变）。
/// </summary>
public sealed class ConsumeChessboardMoveCommand : AbstractAsyncCommand
{
    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.ConsumeMove();
        return Task.CompletedTask;
    }
}
