// meta-name: 简单UI页面控制器类模板
// meta-description: UI 页面（Page 层）：AutoUiPage + 按需注入 + 事件/异步初始化
// meta-space-indent: 4
using System;
using System.Threading.Tasks;
using Godot;
using GFramework.Core.Abstractions.Controller;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.global;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.enums.ui;

/// <summary>
///     _CLASS_ UI 页面：<see cref="AutoUiPageAttribute" /> 生成 UiKeyStr 与 GetPage()。
///     生成后先补命名空间，并在 <see cref="UiKey" /> 中添加同名页面键。
/// </summary>
[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey._CLASS_), nameof(UiLayer.Page))]
public partial class _CLASS_ : _BASE_, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    // 补齐六种分部：选中挂有本脚本的节点，运行 CreateNodePartials，详见本目录 README.md。
    // 需要节点/系统时取消注释：
    // [GetNode]   private Button StartButton = null!;
    // [GetSystem] private IUiRouter _uiRouter = null!;

    // [BindNodeSignal(nameof(StartButton), nameof(Button.Pressed))]
    // private void OnStartButtonPressed() { }

    public override void _Ready()
    {
        // 只调用实际用到的生成方法：
        // __InjectContextBindings_Generated();   // 按需注入框架服务，业务读写走 CQRS
        // __InjectGetNodes_Generated();          // [GetNode]
        // __BindNodeSignals_Generated();         // [BindNodeSignal]
        RegisterEvents();                         // 先订阅
        _ = ReadyAsync();                         // 再异步初始化
    }

    private async Task ReadyAsync()
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();
            _log.Debug("_CLASS_ ready");
        }
        catch (Exception ex)
        {
            _log.Error("_CLASS_ initialization failed", ex);
        }
    }

    private void RegisterEvents()
    {
        // 可移入 Events 分部；输入在 Signals 中桥接命令，业务事件由系统发布。
        // this.RegisterEvent<SomeEvent>(e => { ... }).UnRegisterWhenNodeExitTree(this);
    }

    public override void _ExitTree()
    {
        // __UnbindNodeSignals_Generated();      // 启用 [BindNodeSignal] 后对应解绑
        // StopAnimations();                    // 按需实现于 Animations 分部
    }
}
