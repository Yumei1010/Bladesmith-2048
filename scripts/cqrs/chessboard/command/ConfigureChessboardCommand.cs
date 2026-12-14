using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子切换规则预设并守护尺寸与格子数组不变量；预算重置由业务系统显式组合。
/// </summary>
public sealed class ConfigureChessboardCommand : AbstractAsyncCommand
{
    public required string ProfileId { get; set; }

    protected override Task OnExecuteAsync()
    {
        var profile = ChessboardProfile.Find(ProfileId);
        this.GetModel<ChessboardModel>()!.Configure(profile);
        return Task.CompletedTask;
    }
}
