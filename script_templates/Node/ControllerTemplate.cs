// meta-name: 控制器节点
// meta-description: 通用节点：生命周期 + CQRS 交互（语法糖按需注入）
// meta-space-indent: 4
using System;
using System.Threading.Tasks;
using Godot;
using GFramework.Core.Abstractions.Controller;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.global;

/// <summary>
///     _CLASS_ 节点：负责生命周期与 CQRS 交互。
///     生成后先补命名空间：<c>namespace Bladesmith2048.scripts.&lt;domain&gt;;</c>
/// </summary>
[Log]
[ContextAware]
public partial class _CLASS_ : _BASE_, IController
{
    // 补齐分部：选中挂有本脚本的节点，运行命令面板中的 CreateNodePartials。
    // Dependencies / Properties / Signals / Events / Styles / Animations，详见本目录 README.md。
    // 需要架构组件时取消注释（用哪个开哪个）：
    // [GetSystem] private IUiRouter _uiRouter = null!;
    // [GetNode]   private Label _statusLabel = null!;

    public override void _Ready()
    {
        // 只调用实际用到的生成方法，顺序不能乱：
        // __InjectContextBindings_Generated();   // 按需注入框架服务，业务读写走 CQRS
        // __InjectGetNodes_Generated();          // [GetNode]
        // __BindNodeSignals_Generated();         // [BindNodeSignal]
        RegisterEvents();                         // 先订阅，避免初始化期间漏事件
        _ = ReadyAsync();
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
        // 可移入 Events 分部；该分部只订阅和响应事件，不发布业务事件。
        // this.RegisterEvent<SomeEvent>(e => { ... }).UnRegisterWhenNodeExitTree(this);
    }

    public override void _ExitTree()
    {
        // __UnbindNodeSignals_Generated();      // 启用 [BindNodeSignal] 后对应解绑
        // StopAnimations();                    // 按需实现于 Animations 分部
    }
}
