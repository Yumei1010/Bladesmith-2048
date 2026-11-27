using GFramework.Core.Command;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子重置剩余移动次数为当前预设的初始值。
/// </summary>
public sealed class ResetChessboardBudgetCommand : AbstractAsyncCommand
{
    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.ResetBudget();
        return Task.CompletedTask;
    }
}
