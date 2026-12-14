using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     原子重置设置模型数据：仅恢复默认模型目标值，不触发引擎应用与事件。
/// </summary>
public sealed class ResetSettingsDataCommand : AbstractAsyncCommand
{
    protected override Task OnExecuteAsync()
    {
        this.GetModel<ISettingsModel>()!.ResetAll();
        return Task.CompletedTask;
    }
}
