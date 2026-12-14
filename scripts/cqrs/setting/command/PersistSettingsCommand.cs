using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     原子持久化命令：仅将 <see cref="ISettingsModel" /> 当前值写回存储仓库。
/// </summary>
public sealed class PersistSettingsCommand : AbstractAsyncCommand
{
    protected override async Task OnExecuteAsync()
    {
        await this.GetModel<ISettingsModel>()!.SaveAllAsync().ConfigureAwait(false);
    }
}
