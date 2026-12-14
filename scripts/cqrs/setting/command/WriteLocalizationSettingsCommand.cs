using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     原子写本地化语言设置：仅更新 <see cref="ISettingsModel" /> 的 <see cref="LocalizationSettings" />，不触发应用与事件。
/// </summary>
public sealed class WriteLocalizationSettingsCommand : AbstractAsyncCommand
{
    public required string Language { get; init; }

    protected override Task OnExecuteAsync()
    {
        this.GetModel<ISettingsModel>()!.GetData<LocalizationSettings>().Language = Language;
        return Task.CompletedTask;
    }
}
