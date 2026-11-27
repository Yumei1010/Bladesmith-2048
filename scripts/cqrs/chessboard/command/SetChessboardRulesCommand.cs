using GFramework.Core.Abstractions.Environment;
using GFramework.Core.Command;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     开发环境切换棋盘规则预设；生产环境直接忽略。事件由 <see cref="ChessboardStartSystem" /> 广播。
/// </summary>
/// <remarks>必须是异步命令：Godot 侧禁止同步 CQRS 入口。</remarks>
public sealed class SetChessboardRulesCommand(SetChessboardRulesCommandInput input)
    : AbstractAsyncCommand<SetChessboardRulesCommandInput>(input)
{
    protected override async Task OnExecuteAsync(SetChessboardRulesCommandInput input)
    {
        var environment = this.GetService<IEnvironment>();
        if (!string.Equals(environment?.Name, GameConstants.Development, StringComparison.Ordinal))
            return;

        await this.GetSystem<ChessboardStartSystem>()!
            .ApplyProfileAsync(input.ProfileId)
            .ConfigureAwait(false);
    }
}
