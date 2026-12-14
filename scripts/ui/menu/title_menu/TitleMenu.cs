using Godot;
using GFramework.Core.Abstractions.Controller;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.ui.menu.title_menu;

/// <summary>
///     标题菜单：开始→棋盘 / 继续·图鉴·选项→导航命令 / 退出→结束进程。
/// </summary>
[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.TitleMenu), nameof(UiLayer.Page))]
public partial class TitleMenu : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    private int _pageSessionId;

    /// <summary>
    ///     节点就绪：递增会话 → 架构注入 → 节点注入 → 信号绑定 → 异步初始化。
    /// </summary>
    public override void _Ready()
    {
        var session = ++_pageSessionId;
        __InjectContextBindings_Generated();
        __InjectGetNodes_Generated();
        __BindNodeSignals_Generated();
        _ = ReadyAsync(session);
    }

    /// <summary>退出场景树：失效会话并解绑生成器绑定的信号（防泄漏）。</summary>
    public override void _ExitTree()
    {
        _pageSessionId++;
        __UnbindNodeSignals_Generated();
    }
}
