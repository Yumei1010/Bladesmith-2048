using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Setting;
using GFramework.Godot.Setting;
using Bladesmith2048.scripts.framework.localization;

namespace Bladesmith2048.Tests;

/// <summary>
///     项目语言映射测试：设置存储值（zhs/eng）与框架默认值（展示名）都能正确解析。
/// </summary>
public class BladesmithLocalizationMapTests
{
    private static LocalizationSettings Data(string language)
    {
        var model = new SettingsModel<ISettingsDataRepository>(null, null);
        model.GetData<LocalizationSettings>().Language = language;
        return model.GetData<LocalizationSettings>();
    }

    [Theory]
    [InlineData("zhs", "zh_CN", "zhs")]
    [InlineData("eng", "en", "eng")]
    [InlineData("简体中文", "zh_CN", "zhs")]
    public void 解析_语言码与展示名都能落到正确locale(string stored, string godotLocale, string frameworkLanguage)
    {
        var map = BladesmithLocalizationMap.Create();
        var data = Data(stored);

        Assert.Equal(godotLocale, map.ResolveGodotLocale(data.Language));
        Assert.Equal(frameworkLanguage, map.ResolveFrameworkLanguage(data.Language));
    }

    [Fact]
    public void 未知语言_fallback英文_不会崩()
    {
        var map = BladesmithLocalizationMap.Create();

        Assert.Equal("en", map.ResolveGodotLocale("klingon"));
        Assert.Equal("eng", map.ResolveFrameworkLanguage("klingon"));
    }

    [Fact]
    public void 默认值_重置后_重置语言不是英文()
    {
        // 回归：框架 LocalizationSettings.Reset() 会把语言设回展示名「简体中文」，
        // 若映射不含该键，重置设置会把界面切成英文
        var map = BladesmithLocalizationMap.Create();
        var model = new SettingsModel<ISettingsDataRepository>(null, null);
        model.GetData<LocalizationSettings>().Reset();

        Assert.Equal("zh_CN", map.ResolveGodotLocale(model.GetData<LocalizationSettings>().Language));
    }
}
