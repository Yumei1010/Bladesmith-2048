using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

namespace Bladesmith2048.scripts.framework.localization;

/// <summary>
///     项目语言映射：把设置存储值（语言码）解析为 Godot locale 与框架语言码。
/// </summary>
/// <remarks>
///     <para>语言码的唯一口径是 <c>resource/localization</c> 目录名（当前 zhs/eng）；
///     框架 <see cref="LocalizationSettings" /> 的默认值是展示名「简体中文」，重置设置会回到它，
///     因此映射必须同时兼容两种键，否则重置后会 fallback 到英文。</para>
///     <para>新增语言 = 新增 localization 目录 + 这里补两个键。</para>
/// </remarks>
public static class BladesmithLocalizationMap
{
    /// <summary>展示名 → Godot locale（兼容框架默认值，重置后仍正确）。</summary>
    private static readonly IReadOnlyDictionary<string, string> _godotLocaleMap = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["简体中文"] = "zh_CN",
        ["zhs"] = "zh_CN",
        ["eng"] = "en"
    };

    /// <summary>展示名 → 框架语言码（兼容框架默认值，重置后仍正确）。</summary>
    private static readonly IReadOnlyDictionary<string, string> _frameworkLanguageMap = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["简体中文"] = "zhs",
        ["zhs"] = "zhs",
        ["eng"] = "eng"
    };

    /// <summary>供 ModelModule 注册的项目语言映射。</summary>
    public static LocalizationMap Create() => new(_godotLocaleMap, _frameworkLanguageMap);
}
