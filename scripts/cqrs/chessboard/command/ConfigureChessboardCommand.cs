using GFramework.Core.Command;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子切换规则预设：换预设 + 重置次数；尺寸变化时重建格子缓冲。
/// </summary>
public sealed class ConfigureChessboardCommand : AbstractAsyncCommand
{
    /// <summary>目标规则预设 id。</summary>
    public required string ProfileId { get; set; }

    protected override Task OnExecuteAsync()
    {
        var profile = ChessboardProfile.Find(ProfileId);
        this.GetModel<ChessboardModel>()!.Configure(profile);
        return Task.CompletedTask;
    }
}
