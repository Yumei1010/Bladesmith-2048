using GFramework.Core.Abstractions.Controller;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.ui.page.main_page;

[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.MainPage), nameof(UiLayer.Page))]
public partial class MainPage : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    /// <summary>
    ///     节点就绪：节点注入 → 事件注册 → 异步初始化。
    /// </summary>
    public override void _Ready()
    {
        __InjectGetNodes_Generated();          // [GetNode] 节点字段注入
        RegisterEvents();                      // 先订阅事件，避免错过初始化期间发出的事件
        _ = ReadyAsync();                      // 架构就绪后的异步初始化
    }

    /// <summary>退出场景树：接了 [BindNodeSignal] 后在此解绑生成器绑定的信号（防泄漏）。</summary>
    public override void _ExitTree()
    {
        
    }

    /// <summary>把取景框移到某个房间锚点；null = 回主视图（TitleMenuNode 锚点）。</summary>
    private void MoveCameraToView(Node2D? view)
    {
        Player.Position = view is null ? TitleMenuNode.Position : view.Position;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
            return;

        GetViewport().SetInputAsHandled();
        MoveCameraToView(null);
    }
}
