using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     原子写画面设置：仅更新 <see cref="ISettingsModel" /> 的 <see cref="GraphicsSettings" />，不触发应用与事件。
/// </summary>
public sealed class WriteGraphicsSettingsCommand : AbstractAsyncCommand
{
    public bool? Fullscreen { get; init; }

    public int? ResolutionWidth { get; init; }

    public int? ResolutionHeight { get; init; }

    protected override Task OnExecuteAsync()
    {
        var graphics = this.GetModel<ISettingsModel>()!.GetData<GraphicsSettings>();
        if (Fullscreen is { } fullscreen)
        {
            graphics.Fullscreen = fullscreen;
        }

        if (ResolutionWidth is { } width)
        {
            graphics.ResolutionWidth = width;
        }

        if (ResolutionHeight is { } height)
        {
            graphics.ResolutionHeight = height;
        }

        return Task.CompletedTask;
    }
}
