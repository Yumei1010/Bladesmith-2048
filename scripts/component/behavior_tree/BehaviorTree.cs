using Bladesmith2048.scripts.component.behavior_tree.core;
using Bladesmith2048.scripts.enums.behavior_tree;
using Godot;

namespace Bladesmith2048.scripts.component.behavior_tree;

/// <summary>
///     行为树根节点：把场景配置构建成稳定的纯任务图并驱动它。
/// </summary>
/// <remarks>
///     <para>运行开始（第一次推进）时构建任务图；运行期父子关系与参数冻结，
///     停止后显式 <see cref="Rebuild" /> 才采用新场景配置。
///     根必须恰好一个行为子节点；嵌套 <see cref="BehaviorTree" /> 根被拒绝，
///     只允许一个运行器与一个 Godot 帧驱动者。</para>
///     <para><see cref="AutoTick" /> 为 true 时由 <c>_Process</c> 推进；手动 <see cref="Tick" /> 必须传时间量
///     且要求 AutoTick=false（两种入口不允许同时驱动）。
///     上次终结后按 <see cref="RestartOnCompletion" />（默认 true）先 Reset 再开始新一次执行；
///     纯任务本身保持终态。</para>
///     <para>子节点增删只标记图失效：下次推进中止旧图、停止自动执行并要求 Rebuild；
///     移除 Running 子节点不会被判为成功。<c>_ExitTree</c> 中止并停止执行，
///     重新入树不会恢复中途游标；黑板默认保留，调用方显式选择清理。</para>
/// </remarks>
[Log]
public partial class BehaviorTree : BehaviorNode
{
    private readonly BehaviorContext _context = new();
    private BehaviorRunner? _runner;
    private bool _graphInvalid;
    private bool _invalidReported;
    private Exception? _buildFault;

    /// <summary>是否自动逐帧驱动（true 时每帧执行一次，false 时可手动调用 <see cref="Tick" />）。</summary>
    [Export]
    public bool AutoTick { get; set; } = true;

    /// <summary>上次终结后的下一帧是否先 Reset 再开始新一次执行（默认 true）。</summary>
    [Export]
    public bool RestartOnCompletion { get; set; } = true;

    /// <summary>根任务的上一次执行结果；未构建/未执行过时为 <see langword="null" />。</summary>
    public NodeStatus? LastStatus => _runner?.LastStatus;

    /// <summary>本树的执行上下文（帧间隔与共享黑板）；Rebuild 保留黑板，Restart 可显式清除。</summary>
    public BehaviorContext TreeContext => _context;

    /// <summary>
    ///     手动执行一帧：从根开始评估整棵子树。
    /// </summary>
    /// <param name="delta">距上一帧的时间量（必填，无默认值）。</param>
    /// <exception cref="InvalidOperationException">AutoTick 已启用、图已失效或运行器已停止/故障。</exception>
    public NodeStatus Tick(double delta)
    {
        if (AutoTick)
            throw new InvalidOperationException(
                $"Behavior tree '{Name}' has AutoTick enabled; manual Tick is not allowed.");

        return Advance(delta, automatic: false);
    }

    /// <summary>执行便利入口：与手动 <see cref="Tick" /> 相同的严格规则（不走自动驱动路径）。</summary>
    public override NodeStatus Execute(BehaviorContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (AutoTick)
            throw new InvalidOperationException(
                $"Behavior tree '{Name}' has AutoTick enabled; manual execution is not allowed.");

        return Advance(context.Delta, automatic: false);
    }

    /// <summary>
    ///     中止旧图并按当前场景配置重建任务图；之后允许下一次推进。
    /// </summary>
    /// <remarks>旧图清理回调对有效执行对象恰好一次；已失效节点不再调用其用户回调。</remarks>
    public void Rebuild()
    {
        _runner?.Stop();
        _runner = null;
        _buildFault = null;
        _invalidReported = false;
        ResetTaskCaches();

        // 显式调用：构建失败直接抛给调用方
        BuildGraph();

        _graphInvalid = false;
    }

    /// <summary>停止执行：对根执行 Abort（自然完成的终态保留）；黑板默认保留。</summary>
    public void Stop() => _runner?.Stop();

    /// <summary>停止并重置根任务，之后允许下一次推进；是否清黑板由参数决定。</summary>
    /// <exception cref="InvalidOperationException">图已失效（应先 Rebuild）。</exception>
    public void Restart(bool clearBlackboard = false)
    {
        if (_graphInvalid)
            throw new InvalidOperationException(
                $"Behavior tree '{Name}' graph is invalid after child changes; call Rebuild() first.");

        if (_runner is null)
            BuildGraph();

        _runner!.Restart(clearBlackboard);
    }

    /// <summary>自动驱动模式下的逐帧更新。</summary>
    public override void _Process(double delta)
    {
        if (AutoTick)
            _ = Advance(delta, automatic: true);
    }

    /// <summary>退出场景树：中止并停止执行；重新入树不会恢复中途游标，需显式 Restart/Rebuild。</summary>
    public override void _ExitTree()
    {
        _runner?.Stop();
    }

    /// <summary>根节点不作为子任务被构建；嵌套根在父级构建时已被拒绝。</summary>
    protected internal override BehaviorTask BuildTaskCore() =>
        throw new InvalidOperationException(
            $"Behavior tree root '{Name}' cannot be built as a child task; it drives the tree itself.");

    /// <summary>子节点增删通知：只标记图失效，不在通知栈里执行用户中止。</summary>
    internal void MarkGraphInvalid()
    {
        // 首次构建前的拼装不算失效
        if (_runner is not null)
            _graphInvalid = true;
    }

    /// <summary>推进一帧；automatic 为自动驱动路径（失败静默，不逐帧重试），手动路径严格抛错。</summary>
    private NodeStatus Advance(double delta, bool automatic)
    {
        if (_graphInvalid)
        {
            if (!automatic)
                throw new InvalidOperationException(
                    $"Behavior tree '{Name}' graph is invalid after child changes; call Rebuild().");

            StopForInvalidGraph();
            return LastStatus ?? NodeStatus.Failure;
        }

        if (_buildFault is not null)
        {
            // 已记录过构建失败：自动驱动不逐帧重试同一异常
            if (automatic)
                return LastStatus ?? NodeStatus.Failure;

            throw new InvalidOperationException(
                $"Behavior tree '{Name}' failed to build its task graph; call Rebuild() after fixing the scene.",
                _buildFault);
        }

        if (_runner is null)
        {
            try
            {
                BuildGraph();
            }
            catch (Exception error)
            {
                _buildFault = error;
                _log.Warn($"Behavior tree '{Name}' failed to build its task graph: {error.Message}");
                if (automatic)
                    return LastStatus ?? NodeStatus.Failure;

                throw new InvalidOperationException(
                    $"Behavior tree '{Name}' failed to build its task graph; call Rebuild() after fixing the scene.",
                    error);
            }
        }

        if (!_runner.IsActive)
        {
            if (automatic)
                return LastStatus ?? NodeStatus.Failure;

            throw new InvalidOperationException(
                _runner.Fault is not null
                    ? $"Behavior tree '{Name}' has faulted; call Restart() or Rebuild()."
                    : $"Behavior tree '{Name}' is stopped; call Restart() or Rebuild().");
        }

        return TickRunner(delta, automatic);
    }

    private NodeStatus TickRunner(double delta, bool automatic)
    {
        // 上次终结后的下一帧先 Reset 再开始（纯任务本身保持终态）
        if (RestartOnCompletion && _runner.LastStatus is NodeStatus.Success or NodeStatus.Failure)
            _runner.Restart();

        try
        {
            return _runner.Tick(delta);
        }
        catch (Exception error) when (automatic)
        {
            _log.Warn($"Behavior tree '{Name}' execution stopped: {error.Message}");
            return NodeStatus.Failure;
        }
    }

    /// <summary>图失效的受控停止点：中止旧图（清理回调恰好一次），停止自动执行并要求 Rebuild。</summary>
    private void StopForInvalidGraph()
    {
        if (_invalidReported)
            return;

        _invalidReported = true;
        _runner?.Stop();
        _log.Warn(
            $"Behavior tree '{Name}' graph invalidated by child changes; execution stopped. Call Rebuild().");
    }

    /// <summary>递归清空场景节点的任务缓存，确保 Rebuild 构建全新任务图。</summary>
    private void ResetTaskCaches()
    {
        foreach (var child in GetChildren())
        {
            if (child is not BehaviorNode behavior)
                continue;

            behavior.ResetTask();
            foreach (var descendant in CollectBehaviorDescendants(behavior))
                descendant.ResetTask();
        }
    }

    /// <summary>收集行为子树中全部后代节点（不含自身）。</summary>
    private static IEnumerable<BehaviorNode> CollectBehaviorDescendants(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not BehaviorNode behavior)
                continue;

            yield return behavior;
            foreach (var descendant in CollectBehaviorDescendants(behavior))
                yield return descendant;
        }
    }

    /// <summary>按当前场景子节点构建任务图并创建运行器。</summary>
    private void BuildGraph()
    {
        var children = GetChildren().OfType<BehaviorNode>().ToList();
        var nestedRoots = children.OfType<BehaviorTree>().ToList();
        if (nestedRoots.Count > 0)
            throw new InvalidOperationException(
                $"Behavior tree root '{Name}' cannot contain a nested BehaviorTree root ('{nestedRoots[0].Name}').");

        if (children.Count != 1)
            throw new InvalidOperationException(
                $"Behavior tree root '{Name}' must have exactly one behavior child, but has {children.Count}.");

        _runner = new BehaviorRunner(children[0].GetOrCreateTask(), _context);
    }
}
