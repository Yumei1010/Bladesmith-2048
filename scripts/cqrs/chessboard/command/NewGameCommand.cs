using GFramework.Core.Command;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     开新局：交给 <see cref="ChessboardStartSystem" />，事件由系统广播。
/// </summary>
/// <remarks>必须是异步命令：Godot 侧禁止同步 CQRS 入口。</remarks>
public sealed class NewGameCommand : AbstractAsyncCommand
{
    protected override async Task OnExecuteAsync() =>
        await this.GetSystem<ChessboardStartSystem>()!.StartAsync().ConfigureAwait(false);
}
