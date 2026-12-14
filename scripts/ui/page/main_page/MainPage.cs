using GFramework.Core.Abstractions.Controller;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.cqrs.main_page.command;
using Bladesmith2048.scripts.cqrs.main_page.command.input;
using Bladesmith2048.scripts.enums.ui;
using Bladesmith2048.scripts.framework.command;

namespace Bladesmith2048.scripts.ui.page.main_page;

[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.MainPage), nameof(UiLayer.Page))]
public partial class MainPage : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    private int _pageSessionId;

    /// <summary>
    ///     节点就绪：递增页面会话 → 节点注入 → 事件注册 → 异步初始化。
    /// </summary>
    public override void _Ready()
    {
        var session = ++_pageSessionId;
        __InjectGetNodes_Generated();          // [GetNode] 节点字段注入
        RegisterEvents(session);               // 先订阅事件，避免错过初始化期间发出的事件
        _ = ReadyAsync(session);               // 架构就绪后的异步初始化
    }

    /// <summary>退出场景树：递增会话令牌拦截在途回调（事件订阅随树退出自动解除）。</summary>
    public override void _ExitTree()
    {
        _pageSessionId++;
    }

    /// <summary>把取景框移到目标分区对应的房间锚点。</summary>
    private void MoveCameraToSection(MainPageSection section)
    {
        var target = section switch
        {
            MainPageSection.Saved => SavedMenuNode,
            MainPageSection.Collection => CollectionMenuNode,
            MainPageSection.Option => OptionMenuNode,
            _ => TitleMenuNode
        };

        Player.Position = target.Position;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        this.SendCommandDetached(
            new NavigateMainPageSectionCommand(
                new NavigateMainPageSectionCommandInput { Section = MainPageSection.Title }),
            _log);
    }
}
