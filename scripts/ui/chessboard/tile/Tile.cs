using Godot;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

/// <summary>
///     一个方块：背景色与数字随数值变化。
/// </summary>
/// <remarks>
///     <para>新版样式：根节点本身就是 Button，数字直接写在按钮上，
///     底色改按钮的各状态样式盒（normal/hover/pressed/disabled/focus 统一上色）。</para>
///     <para>由棋盘页面复用实例（空格只隐藏、不销毁），所以颜色必须每次可覆盖。</para>
/// </remarks>
[Log]
[ContextAware]
public partial class Tile : Button
{
    private StyleBoxFlat? _styleCache;
    private Tween? _jellyTween;

    /// <summary>果冻：横向压扁幅度。</summary>
    [Export] public Vector2 JellySquash { get; set; } = new(0.82f, 1.18f);

    /// <summary>果冻：纵向拉长幅度。</summary>
    [Export] public Vector2 JellyStretch { get; set; } = new(1.16f, 0.88f);

    /// <summary>果冻：回弹幅度。</summary>
    [Export] public Vector2 JellyRebound { get; set; } = new(0.94f, 1.06f);

    /// <summary>果冻：每段时长（秒）。</summary>
    [Export] public float JellyStepDuration { get; set; } = 0.06f;

    /// <summary>果冻：归位时长（秒）。</summary>
    [Export] public float JellySettleDuration { get; set; } = 0.10f;

    /// <summary>果冻：过渡曲线。</summary>
    [Export] public Tween.TransitionType JellyTransition { get; set; } = Tween.TransitionType.Sine;

    /// <summary>果冻：缓动方式。</summary>
    [Export] public Tween.EaseType JellyEase { get; set; } = Tween.EaseType.Out;

    /// <summary>上色的状态样式盒槽位。</summary>
    private static readonly string[] StyleSlots = ["normal", "hover", "pressed", "disabled", "focus"];

    public override void _Ready()
    {
        Self = this;
        __BindNodeSignals_Generated();
    }

    public override void _ExitTree() => __UnbindNodeSignals_Generated();

    /// <summary>果冻 Q 弹：参数取自导出属性（场景里可调），以自身中心为轴。</summary>
    public void PlayJelly()
    {
        _jellyTween?.Kill();
        OffsetTransformEnabled = true;

        _jellyTween = CreateTween().SetTrans(JellyTransition).SetEase(JellyEase);
        _jellyTween.TweenProperty(this, "offset_transform_scale", JellySquash, JellyStepDuration);
        _jellyTween.TweenProperty(this, "offset_transform_scale", JellyStretch, JellyStepDuration);
        _jellyTween.TweenProperty(this, "offset_transform_scale", JellyRebound, JellyStepDuration);
        _jellyTween.TweenProperty(this, "offset_transform_scale", Vector2.One, JellySettleDuration);
    }

    /// <summary>设置显示数值：文本、背景色、字号一起换。</summary>
    public void SetValue(int value)
    {
        Text = value.ToString();
        AddThemeFontSizeOverride("font_size", value >= 1024 ? 40 : 64);
        AddThemeColorOverride("font_color", TextColorFor(value));

        var style = StyleFor(value);
        foreach (var slot in StyleSlots)
            AddThemeStyleboxOverride(slot, style);
    }

    /// <summary>数值 → 背景样式（复用同一份 style 副本，避免每次新建）。</summary>
    private StyleBoxFlat StyleFor(int value)
    {
        if (_styleCache == null)
        {
            // 以场景里 normal 槽的样式为底（保留圆角/描边），只换底色
            _styleCache = (StyleBoxFlat)GetThemeStylebox("normal").Duplicate();
        }

        _styleCache.BgColor = ColorFor(value);
        return _styleCache;
    }

    /// <summary>经典 2048 配色，按数值分段。</summary>
    private static Color ColorFor(int value) => value switch
    {
        2 => Color.FromHtml("3b4a5a"),
        4 => Color.FromHtml("43607a"),
        8 => Color.FromHtml("c98a5b"),
        16 => Color.FromHtml("c9744a"),
        32 => Color.FromHtml("c95c4a"),
        64 => Color.FromHtml("c9423b"),
        128 => Color.FromHtml("d4ae43"),
        256 => Color.FromHtml("d49a3a"),
        512 => Color.FromHtml("d48231"),
        1024 => Color.FromHtml("7c9f5a"),
        2048 => Color.FromHtml("5a9f7f"),
        _ => Color.FromHtml("8f5bd4")
    };

    /// <summary>浅色底用深字，深色底用浅字。</summary>
    private static Color TextColorFor(int value) =>
        value is >= 128 and < 1024 ? Color.FromHtml("2a2f36") : Color.FromHtml("f2f5f8");
}
