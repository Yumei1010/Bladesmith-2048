using Godot;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

/// <summary>
///     一个方块：背景色、金属材质层与数字随数值变化。
/// </summary>
[Log]
[ContextAware]
public partial class Tile : Button
{
    public override void _Ready()
    {
        __InjectGetNodes_Generated();

        Self = this;
        OffsetTransformEnabled = true;

        __BindNodeSignals_Generated();
    }

    public override void _ExitTree()
    {
        StopAllAnimations();
        ClearStyleCaches();
        __UnbindNodeSignals_Generated();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            OnThemeChanged();
        }
    }

    /// <summary>设置显示数值：文本、阶梯色、三态边框、表面材质层与材料代号一起更新。</summary>
    public void SetValue(int value)
    {
        _currentValue = value;
        Text = value.ToString();
        ApplyValueStyle(value);
    }
}
