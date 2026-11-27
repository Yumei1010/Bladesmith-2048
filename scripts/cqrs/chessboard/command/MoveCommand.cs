using GFramework.Core.Command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     走一步：交给 <see cref="ChessboardMoveSystem" />，事件由系统广播。
/// </summary>
/// <remarks>必须是异步命令：Godot 侧禁止同步 CQRS 入口。</remarks>
public sealed class MoveCommand(MoveCommandInput input) : AbstractAsyncCommand<MoveCommandInput>(input)
{
    protected override async Task OnExecuteAsync(MoveCommandInput input) =>
        await this.GetSystem<ChessboardMoveSystem>()!.TryMoveAsync(input.Direction).ConfigureAwait(false);
}
