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
        StopSlide();
        ResetHoverInteraction();
        __UnbindNodeSignals_Generated();
    }

    /// <summary>设置显示数值：文本、冶金阶梯色、三态边框、像素表面层与材料代号一起更新。</summary>
    public void SetValue(int value)
    {
        Text = value.ToString();
        ApplyValueStyle(value);
    }
}
