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
///     <para>滑动保留原有实例，合并完成后再更新数值或释放被合入的方块。</para>
/// </remarks>
[Log]
[ContextAware]
public partial class Tile : Button
{
    private StyleBoxFlat? _styleCache;

    /// <summary>上色的状态样式盒槽位。</summary>
    private static readonly string[] StyleSlots = ["normal", "hover", "pressed", "disabled", "focus"];

    public override void _Ready()
    {
        __InjectGetNodes_Generated();

        Self = this;
        OffsetTransformEnabled = true;

        __BindNodeSignals_Generated();


    }

    public override void _ExitTree()
    {
        StopSlide();
        ResetHoverInteraction();
        __UnbindNodeSignals_Generated();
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
}
