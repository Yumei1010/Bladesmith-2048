using GFramework.Core.Abstractions.Controller;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Godot;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.ui.menu;

/// <summary>
///     UI 页面分部模板（完整用法见 <c>script_templates/Node/README.md</c>）。
/// </summary>
[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.MainMenu), nameof(UiLayer.Page))]
public partial class TemplatePage : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    public override void _Ready()
    {
        var session = ++_pageSessionId;
        __InjectContextBindings_Generated();
        __InjectGetNodes_Generated();
        __BindNodeSignals_Generated();
        RegisterEvents(session);
        _ = ReadyAsync(session);
    }

    public override void _ExitTree()
    {
        _pageSessionId++;
        __UnbindNodeSignals_Generated();
    }
}
