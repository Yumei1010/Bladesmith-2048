using Godot;
using GFramework.Core.Abstractions.Controller;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.ui.panel.option_panel;

/// <summary>
///     设置弹窗：从屏幕下方弹到正中，Done/Cancel/Esc 收起，Undo 恢复默认设置。
/// </summary>
/// <remarks>
///     主文件仅保留生命周期与输入出口；入场/退场/悬停补间归属 <c>OptionPanel.Animations.cs</c>。
/// </remarks>
[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.OptionPanel), nameof(UiLayer.Overlay))]
public partial class OptionPanel : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    public override void _Ready()
    {
        var session = ++_pageSessionId;
        __InjectContextBindings_Generated();
        __InjectGetNodes_Generated();
        __BindNodeSignals_Generated();
        _ = ReadyAsync(session);

        PlayEnter();
    }

    /// <summary>Esc 收起弹窗。</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        PlayExit();
    }

    /// <summary>退出场景树：失效会话、中止全部动画并解绑信号，杜绝退出后迟到回调。</summary>
    public override void _ExitTree()
    {
        _pageSessionId++;
        StopAnimations();
        __UnbindNodeSignals_Generated();
    }
}
