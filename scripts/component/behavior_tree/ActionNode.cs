using Bladesmith2048.scripts.component.behavior_tree.core;
using Bladesmith2048.scripts.enums.behavior_tree;
using Godot;

namespace Bladesmith2048.scripts.component.behavior_tree;

/// <summary>
///     动作节点：执行一个具体动作，是行为树的叶子节点。
///     支持两种绑定方式（二选一，委托优先于 Callable）：
///     <list type="bullet">
///         <item><description>在编辑器中把 <see cref="Action" /> 设为任意节点的某个方法（返回 int 状态 / bool / void）</description></item>
///         <item><description>通过 <see cref="SetAction" /> 注入 C# 委托（无参与带上下文共用一个规范槽，最后一次设置生效）</description></item>
///     </list>
/// </summary>
/// <remarks>
///     <para>节点是配置投影：构建任务时读取当前绑定；运行期修改委托/绑定只影响下一次 Rebuild。
///     节点被释放后不再调用其用户委托与清理回调（由适配层报告失效）。</para>
///     <para>错误 Callable 与不支持的返回值不会默认为成功：返回未定义 int 枚举值或
///     不支持的 Variant 类型时抛出异常（由运行器按故障处理）；void 视为成功。</para>
/// </remarks>
[Log]
public partial class ActionNode : BehaviorNode
{
    private Func<BehaviorContext, NodeStatus>? _actionSlot;
    private Action<BehaviorContext>? _abortSlot;

    /// <summary>构建任务时缓存的节点名：节点被释放后的错误信息仍可用。</summary>
    private string _builtName = string.Empty;

    /// <summary>
    ///     要调用的 Godot 方法（可在编辑器绑定，或代码调用 <see cref="SetAction" /> 注入委托）。
    /// </summary>
    /// <remarks>委托槽非空时优先使用委托；运行期修改只影响下一次 Rebuild。</remarks>
    [Export]
    public Callable Action { get; set; }

    /// <summary>通过 C# 委托注入动作逻辑（覆盖已有委托设置）。</summary>
    public void SetAction(Func<NodeStatus> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _actionSlot = _ => action();
    }

    /// <summary>通过带执行上下文的委托注入动作逻辑（可读取 <see cref="BehaviorContext.Delta" /> 与黑板）。</summary>
    public void SetAction(Func<BehaviorContext, NodeStatus> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _actionSlot = action;
    }

    /// <summary>注入中止清理委托：本叶子仍在 Running 时被中止会调用它恰好一次（最后一次设置生效）。</summary>
    public void SetAbortHandler(Action<BehaviorContext> abortHandler)
    {
        ArgumentNullException.ThrowIfNull(abortHandler);
        _abortSlot = abortHandler;
    }

    /// <summary>注入中止清理委托（无上下文形态）。</summary>
    public void SetAbortHandler(Action abortHandler)
    {
        ArgumentNullException.ThrowIfNull(abortHandler);
        _abortSlot = _ => abortHandler();
    }

    /// <summary>构建动作任务：绑定当前委托槽或 Callable，并挂失效守卫。</summary>
    protected internal override BehaviorTask BuildTaskCore()
    {
        _builtName = Name;
        var task = new ActionTask();

        if (_actionSlot is not null)
            task.SetAction(ExecuteSlot);
        else if (Action.Delegate is not null || Action.Method != default)
            task.SetAction(_ => ExecuteCallable());

        if (_abortSlot is not null)
            task.SetAbortHandler(AbortSlotGuarded);

        return task;
    }

    /// <summary>执行委托槽；节点已释放时报告失效（不再调用用户委托）。</summary>
    private NodeStatus ExecuteSlot(BehaviorContext context)
    {
        if (!GodotObject.IsInstanceValid(this))
            throw new InvalidOperationException($"Action node '{_builtName}' was freed during execution.");

        return _actionSlot!(context);
    }

    /// <summary>执行 Callable；节点已释放时报告失效。</summary>
    private NodeStatus ExecuteCallable()
    {
        if (!GodotObject.IsInstanceValid(this))
            throw new InvalidOperationException($"Action node '{_builtName}' was freed during execution.");

        return ToStatus(Action.Call());
    }

    /// <summary>中止清理；节点已释放时不再调用用户清理回调。</summary>
    private void AbortSlotGuarded(BehaviorContext context)
    {
        if (!GodotObject.IsInstanceValid(this))
            return;

        _abortSlot!(context);
    }

    /// <summary>
    ///     把 Godot 方法的返回值转换为行为树执行结果。
    ///     <list type="bullet">
    ///         <item><description>int：按 <see cref="NodeStatus" /> 枚举解析；未定义值抛出异常（不默认为失败）</description></item>
    ///         <item><description>bool：true 成功 / false 失败</description></item>
    ///         <item><description>无返回值（void）：视为成功</description></item>
    ///         <item><description>其他类型：抛出异常（不默认为成功）</description></item>
    ///     </list>
    /// </summary>
    private static NodeStatus ToStatus(Variant result)
    {
        switch (result.VariantType)
        {
            case Variant.Type.Int:
            {
                var value = result.AsInt32();
                if (!Enum.IsDefined(typeof(NodeStatus), value))
                    throw new InvalidOperationException(
                        $"Action callable returned an undefined NodeStatus value: {value}.");

                return (NodeStatus)value;
            }

            case Variant.Type.Bool:
                return result.AsBool() ? NodeStatus.Success : NodeStatus.Failure;

            case Variant.Type.Nil:
                return NodeStatus.Success;

            default:
                throw new InvalidOperationException(
                    $"Action callable returned an unsupported return type: {result.VariantType}.");
        }
    }
}
