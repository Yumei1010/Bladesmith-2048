using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     原子写音频设置：仅更新 <see cref="ISettingsModel" /> 的 <see cref="AudioSettings" />，不触发应用与事件。
/// </summary>
public sealed class WriteAudioSettingsCommand : AbstractAsyncCommand
{
    public float? MasterVolume { get; init; }

    public float? BgmVolume { get; init; }

    public float? SfxVolume { get; init; }

    protected override Task OnExecuteAsync()
    {
        var audio = this.GetModel<ISettingsModel>()!.GetData<AudioSettings>();
        if (MasterVolume is { } master)
        {
            audio.MasterVolume = master;
        }

        if (BgmVolume is { } bgm)
        {
            audio.BgmVolume = bgm;
        }

        if (SfxVolume is { } sfx)
        {
            audio.SfxVolume = sfx;
        }

        return Task.CompletedTask;
    }
}
