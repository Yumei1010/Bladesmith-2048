// meta-name: 实体节点
// meta-description: 游戏实体：节点注入、信号桥接、CQRS 事件与池化钩子
// meta-space-indent: 4
using Godot;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Godot.SourceGenerators.Abstractions;

/// <summary>
///     _CLASS_ 实体节点：视图生命周期、CQRS 事件与可选的池化钩子。
///     生成后先补命名空间：<c>namespace Bladesmith2048.scripts.&lt;domain&gt;;</c>
/// </summary>
[Log]
[ContextAware]
public partial class _CLASS_ : _BASE_
{
    // 补齐六种分部：选中挂有本脚本的节点，运行 CreateNodePartials，详见本目录 README.md。
    // 需要子节点/系统时取消注释：
    // [GetNode]   private Panel Visual = null!;
    // [GetSystem] private IUiRouter _uiRouter = null!;

    public override void _Ready()
    {
        // __InjectContextBindings_Generated();   // 按需注入框架服务，业务读写走 CQRS
        // __InjectGetNodes_Generated();          // [GetNode]
        // __BindNodeSignals_Generated();         // [BindNodeSignal]
        RegisterEvents();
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

    // 对象池钩子（实现 IPoolableNode 时启用）：
    // public void OnAcquire() { }
    // public void OnRelease() { }
    // public void OnPoolDestroy() => QueueFree();
}
