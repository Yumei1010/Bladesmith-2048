using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;

namespace Bladesmith2048.scripts.cqrs.setting.query.result;

/// <summary>
///     设置查询结果：一份与设置模型完全解耦的只读快照。
/// </summary>
/// <remarks>
///     框架的设置数据（AudioSettings 等）是可变对象；查询时逐字段拷贝，
///     保证调用方拿不到 Model 内部引用——写设置只能走命令。
/// </remarks>
public sealed record SettingsView(
    float MasterVolume,
    float BgmVolume,
    float SfxVolume,
    bool Fullscreen,
    int ResolutionWidth,
    int ResolutionHeight,
    string Language,
    long StateVersion = 0)
{
    /// <summary>从设置模型取一份快照。</summary>
    /// <param name="model">设置模型。</param>
    /// <param name="stateVersion">当前设置状态版本。</param>
    public static SettingsView From(ISettingsModel model, long stateVersion = 0)
    {
        var audio = model.GetData<AudioSettings>();
        var graphics = model.GetData<GraphicsSettings>();
        var localization = model.GetData<LocalizationSettings>();

        return new SettingsView(
            audio.MasterVolume,
            audio.BgmVolume,
            audio.SfxVolume,
            graphics.Fullscreen,
            graphics.ResolutionWidth,
            graphics.ResolutionHeight,
            localization.Language,
            stateVersion);
    }
}
