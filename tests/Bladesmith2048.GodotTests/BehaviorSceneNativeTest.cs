using Bladesmith2048.scripts.component.behavior_tree;
using Bladesmith2048.scripts.enums.behavior_tree;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     行为树场景适配原生验收（批次 E）：场景构建与任务一致、嵌套根拒绝、停止重启、
///     运行时删改节点、最后设置委托生效、错误 Callable 不默认成功、退出树清理。
/// </summary>
public sealed class BehaviorSceneNativeTest : INativeTest
{
    public string Name => "BehaviorScene.E";

    public async Task RunAsync(NativeTestContext context)
    {
        BuildAndRunConsistency(context);
        NestedRootRejection(context);
        StopAndRestart(context);
        RuntimeChildRemoval(context);
        LastDelegateWins(context);
        CallableValidation(context);
        await ExitTreeCleanup(context);
        await AutoTickDriving(context);
    }

    /// <summary>场景构建与任务一致；RestartOnCompletion 下次推进先 Reset 再开始。</summary>
    private static void BuildAndRunConsistency(NativeTestContext context)
    {
        var calls = 0;
        var root = new BehaviorTree { AutoTick = false };
        var sequence = new SequenceNode();
        var gate = new ConditionNode();
        gate.SetCondition(() => true);
        var action = new ActionNode();
        action.SetAction(() =>
        {
            calls++;
            return NodeStatus.Success;
        });
        sequence.AddChild(gate);
        sequence.AddChild(action);
        root.AddChild(sequence);
        context.Runner.AddChild(root);
        context.AddNode(root);

        // 任务图与场景一致：条件在序列首、动作只执行一次
        context.Equal(NodeStatus.Success, root.Tick(0.016), "sequence run success");
        context.Equal(1, calls, "action executed once");
        context.Equal(NodeStatus.Success, root.LastStatus, "root terminal cached");

        // RestartOnCompletion（默认 true）：下次推进先 Reset 再开始
        context.Equal(NodeStatus.Success, root.Tick(0.016), "restarted run success");
        context.Equal(2, calls, "action executed again after restart-on-completion");

        // 单一任务实例：场景节点的 Execute 转发到根构建的同一实例
        var task = sequence.Task;
        context.True(task is not null, "sequence has task instance");
        var childNode = root.GetChildren()[0];
        context.True(childNode is BehaviorNode behaviorChild && ReferenceEquals(task, behaviorChild.Task),
            "root and child share the same task graph");

        // 终态缓存：RestartOnCompletion=false 时不再执行副作用
        var cachedCalls = 0;
        var root2 = new BehaviorTree { AutoTick = false, RestartOnCompletion = false };
        var action2 = new ActionNode();
        action2.SetAction(() =>
        {
            cachedCalls++;
            return NodeStatus.Success;
        });
        root2.AddChild(action2);
        context.Runner.AddChild(root2);
        context.AddNode(root2);
        context.Equal(NodeStatus.Success, root2.Tick(0.016), "single action success");
        context.Equal(NodeStatus.Success, root2.Tick(0.016), "terminal cached");
        context.Equal(1, cachedCalls, "no side effect after terminal");
    }

    /// <summary>嵌套根拒绝：根多于一个孩子、嵌套 BehaviorTree、组合节点包含嵌套根均确定拒绝。</summary>
    private static void NestedRootRejection(NativeTestContext context)
    {
        // 根有两个行为子节点
        var root = new BehaviorTree { AutoTick = false };
        root.AddChild(new ActionNode());
        root.AddChild(new ActionNode());
        context.Runner.AddChild(root);
        context.AddNode(root);
        var error = context.Throws<InvalidOperationException>(() => root.Tick(0.016), "expected rejection");
        context.True(error.InnerException?.Message.Contains("exactly one behavior child", StringComparison.Ordinal) == true,
            "two children rejected", error.InnerException?.Message ?? "");

        // 根的直接子节点是嵌套 BehaviorTree
        var rootWithNested = new BehaviorTree { AutoTick = false };
        var nested = new BehaviorTree { AutoTick = true };
        nested.AddChild(new ActionNode());
        rootWithNested.AddChild(nested);
        context.Runner.AddChild(rootWithNested);
        context.AddNode(rootWithNested);
        error = context.Throws<InvalidOperationException>(() => rootWithNested.Tick(0.016), "expected rejection");
        context.True(error.InnerException?.Message.Contains("nested BehaviorTree root", StringComparison.Ordinal) == true,
            "nested root rejected", error.InnerException?.Message ?? "");

        // 组合节点包含嵌套根（Godot 4 的 AddChild 不自动脱离旧父节点，显式 Reparent）
        var rootWithNestedInSequence = new BehaviorTree { AutoTick = false };
        var sequence = new SequenceNode();
        nested.Reparent(sequence);
        rootWithNestedInSequence.AddChild(sequence);
        context.Runner.AddChild(rootWithNestedInSequence);
        context.AddNode(rootWithNestedInSequence);
        error = context.Throws<InvalidOperationException>(() => rootWithNestedInSequence.Tick(0.016), "expected rejection");
        context.True(error.InnerException?.Message.Contains("nested BehaviorTree root", StringComparison.Ordinal) == true,
            "nested root in composite rejected", error.InnerException?.Message ?? "");
    }

    /// <summary>停止重启：Running 子树被中止，Restart 后从头开始。</summary>
    private static void StopAndRestart(NativeTestContext context)
    {
        var executions = 0;
        var released = false;
        var root = new BehaviorTree { AutoTick = false };
        var action = new ActionNode();
        action.SetAction(() =>
        {
            executions++;
            return released ? NodeStatus.Success : NodeStatus.Running;
        });
        root.AddChild(action);
        context.Runner.AddChild(root);
        context.AddNode(root);

        context.Equal(NodeStatus.Running, root.Tick(0.016), "gated action running");
        context.Equal(NodeStatus.Running, root.Tick(0.016), "continues running");

        root.Stop();
        var stopped = context.Throws<InvalidOperationException>(() => root.Tick(0.016), "stopped tick refused");
        context.True(stopped.Message.Contains("stopped", StringComparison.Ordinal), "manual tick refused when stopped");

        // 中止后重置：从头开始（重启不继承旧游标/终态）
        root.Restart();
        released = true;
        context.Equal(NodeStatus.Success, root.Tick(0.016), "restart runs from scratch");
        context.Equal(3, executions, "two running frames + final success");
    }

    /// <summary>运行时删改节点：只标记图失效，下次推进拒绝并要求 Rebuild；Rebuild 采用新配置。</summary>
    private static void RuntimeChildRemoval(NativeTestContext context)
    {
        var calls = 0;
        var root = new BehaviorTree { AutoTick = false };
        var sequence = new SequenceNode();
        var first = new ActionNode();
        var second = new ActionNode();
        first.SetAction(() =>
        {
            calls++;
            return NodeStatus.Success;
        });
        second.SetAction(() =>
        {
            calls++;
            return NodeStatus.Success;
        });
        sequence.AddChild(first);
        sequence.AddChild(second);
        root.AddChild(sequence);
        context.Runner.AddChild(root);
        context.AddNode(root);
        context.Equal(NodeStatus.Success, root.Tick(0.016), "initial run success");
        context.Equal(2, calls, "both actions ran");

        // 运行期删除子节点：通知栈里只标记失效，不在通知里执行中止
        context.AddNode(first); // 移出父树后仍由用例负责释放。
        sequence.RemoveChild(first);

        var error = context.Throws<InvalidOperationException>(() => root.Tick(0.016), "expected rejection");
        context.True(error.Message.Contains("graph is invalid", StringComparison.Ordinal) && error.Message.Contains("Rebuild", StringComparison.Ordinal),
            "manual tick rejected on invalid graph");

        // Rebuild 采用新配置：只剩第二个动作
        root.Rebuild();
        context.Equal(NodeStatus.Success, root.Tick(0.016), "rebuild adopts new config");
        context.Equal(3, calls, "only remaining action ran");
    }

    /// <summary>最后设置委托生效：规范槽最后一次设置覆盖先前设置。</summary>
    private static void LastDelegateWins(NativeTestContext context)
    {
        var firstCalls = 0;
        var secondCalls = 0;
        var root = new BehaviorTree { AutoTick = false, RestartOnCompletion = false };
        var action = new ActionNode();
        action.SetAction(() =>
        {
            firstCalls++;
            return NodeStatus.Success;
        });
        action.SetAction(() =>
        {
            secondCalls++;
            return NodeStatus.Success;
        });
        root.AddChild(action);
        context.Runner.AddChild(root);
        context.AddNode(root);
        context.Equal(NodeStatus.Success, root.Tick(0.016), "last delegate wins run");
        context.Equal(0, firstCalls, "earlier delegate not called");
        context.Equal(1, secondCalls, "last delegate called");
    }

    /// <summary>错误 Callable：不支持返回值与未定义枚举不默认为成功；void 视为成功。</summary>
    private static void CallableValidation(NativeTestContext context)
    {
        // float 返回值 → 故障而非成功
        var root = new BehaviorTree { AutoTick = false };
        var action = new ActionNode { Action = Callable.From(() => 0.5f) };
        root.AddChild(action);
        context.Runner.AddChild(root);
        context.AddNode(root);
        var error = context.Throws<InvalidOperationException>(() => root.Tick(0.016), "expected rejection");
        context.True(error.Message.Contains("unsupported return type", StringComparison.Ordinal),
            "float return rejected", error.Message);

        // 未定义 int 枚举值 → 故障而非失败
        var root2 = new BehaviorTree { AutoTick = false };
        var action2 = new ActionNode { Action = Callable.From(() => (NodeStatus)999) };
        root2.AddChild(action2);
        context.Runner.AddChild(root2);
        context.AddNode(root2);
        error = context.Throws<InvalidOperationException>(() => root2.Tick(0.016), "expected rejection");
        context.True(error.Message.Contains("undefined NodeStatus", StringComparison.Ordinal),
            "undefined enum rejected", error.Message);

        // void → 成功
        var root3 = new BehaviorTree { AutoTick = false };
        var action3 = new ActionNode { Action = Callable.From(() => { }) };
        root3.AddChild(action3);
        context.Runner.AddChild(root3);
        context.AddNode(root3);
        context.Equal(NodeStatus.Success, root3.Tick(0.016), "void callable success");
    }

    /// <summary>退出树清理：Running 子树被中止，清理回调对有效执行对象恰好一次，无悬挂。</summary>
    private static async Task ExitTreeCleanup(NativeTestContext context)
    {
        var aborts = 0;
        var root = new BehaviorTree { AutoTick = false };
        var action = new ActionNode();
        action.SetAction(() => NodeStatus.Running);
        action.SetAbortHandler(() => aborts++);
        root.AddChild(action);
        context.Runner.AddChild(root);
        context.AddNode(root);
        context.Equal(NodeStatus.Running, root.Tick(0.016), "running before exit");

        // 直接 Free：_ExitTree 中止 Running 子树并停止执行
        root.Free();
        context.Equal(1, aborts, "abort cleanup exactly once on exit tree");
        await context.WaitFrames(2);
    }

    /// <summary>AutoTick 驱动：_Process 自动推进，等待节点完成后整体终结。</summary>
    private static async Task AutoTickDriving(NativeTestContext context)
    {
        var root = new BehaviorTree();   // AutoTick 默认 true
        root.RestartOnCompletion = false;
        root.AddChild(new WaitNode { Duration = 0.05f });
        context.Runner.AddChild(root);
        context.AddNode(root);

        // headless 引擎时间与墙钟脱钩：轮询直到终结（看门狗兜底防悬挂）
        for (var frame = 0; frame < 200; frame++)
        {
            if (root.LastStatus is NodeStatus.Success or NodeStatus.Failure)
                break;

            await context.WaitFrames(1);
        }

        context.Equal(NodeStatus.Success, root.LastStatus, "auto tick reached success");
        context.False(root.TreeContext.Blackboard is null, "tree context available");
    }
}
