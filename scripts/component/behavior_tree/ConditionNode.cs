using Bladesmith2048.scripts.component.behavior_tree.core;
using Godot;

namespace Bladesmith2048.scripts.component.behavior_tree;

/// <summary>
///     条件节点：判断某个条件是否成立，是行为树的叶子节点。
///     与动作节点的区别：条件节点只做判断、不产生副作用，通常放在序列开头做"闸门"。
///     支持两种绑定方式（二选一，委托优先于 Callable）：
///     <list type="bullet">
///         <item><description>在编辑器中把 <see cref="Condition" /> 设为任意节点的某个方法（返回 bool）</description></item>
///         <item><description>通过 <see cref="SetCondition" /> 注入 C# 委托（无参与带上下文共用一个规范槽，最后一次设置生效）</description></item>
///     </list>
/// </summary>
/// <remarks>
///     节点是配置投影：构建任务时读取当前绑定；运行期修改只影响下一次 Rebuild。
///     节点被释放后不再调用其用户委托；不支持返回值不会默认为成功。
/// </remarks>
[Log]
public partial class ConditionNode : BehaviorNode
{
    private Func<BehaviorContext, bool>? _conditionSlot;

    /// <summary>构建任务时缓存的节点名：节点被释放后的错误信息仍可用。</summary>
    private string _builtName = string.Empty;

    /// <summary>
    ///     要调用的 Godot 方法（返回 bool）。
    /// </summary>
    /// <remarks>委托槽非空时优先使用委托；运行期修改只影响下一次 Rebuild。</remarks>
    [Export]
    public Callable Condition { get; set; }

    /// <summary>通过 C# 委托注入条件判断（覆盖已有委托设置）。</summary>
    public void SetCondition(Func<bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        _conditionSlot = _ => condition();
    }

    /// <summary>通过带执行上下文的委托注入条件判断（可读取 <see cref="BehaviorContext.Delta" /> 与黑板）。</summary>
    public void SetCondition(Func<BehaviorContext, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        _conditionSlot = condition;
    }

    /// <summary>构建条件任务：绑定当前委托槽或 Callable，并挂失效守卫。</summary>
    protected internal override BehaviorTask BuildTaskCore()
    {
        _builtName = Name;
        var task = new ConditionTask();

        if (_conditionSlot is not null)
            task.SetCondition(ExecuteSlot);
        else if (Condition.Delegate is not null || Condition.Method != default)
            task.SetCondition(_ => ToBool(Condition.Call()));

        return task;
    }

    /// <summary>执行委托槽；节点已释放时报告失效（不再调用用户委托）。</summary>
    private bool ExecuteSlot(BehaviorContext context)
    {
        if (!GodotObject.IsInstanceValid(this))
            throw new InvalidOperationException($"Condition node '{_builtName}' was freed during execution.");

        return _conditionSlot!(context);
    }

    /// <summary>
    ///     把 Godot 方法的返回值转换为条件成立与否：bool 原样；void（Nil）视为不成立；
    ///     其他类型抛出异常（不默认为成功）。
    /// </summary>
    private static bool ToBool(Variant result)
    {
        return result.VariantType switch
        {
            Variant.Type.Bool => result.AsBool(),
            Variant.Type.Nil => false,
            _ => throw new InvalidOperationException(
                $"Condition callable returned an unsupported return type: {result.VariantType}."),
        };
    }
}
