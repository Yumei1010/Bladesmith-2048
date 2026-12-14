using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     异常回滚命令：将 <see cref="ChessboardModel" /> 原子还原为写前轻量快照。
/// </summary>
public sealed class RestoreChessboardMementoCommand : AbstractAsyncCommand
{
    public required ChessboardMemento Memento { get; init; }

    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.RestoreMemento(Memento);
        return Task.CompletedTask;
    }
}
