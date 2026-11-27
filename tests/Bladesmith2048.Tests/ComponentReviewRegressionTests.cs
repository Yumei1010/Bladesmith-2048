using Bladesmith2048.scripts.component.hierarchical_state_machine;
using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Input;
using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.Tests;

public sealed class ComponentReviewRegressionTests
{
    private sealed class State(Action? enter = null, Action? process = null, Action? exit = null) : IState
    {
        public void Enter() => enter?.Invoke();
        public void Process(double delta) => process?.Invoke();
        public void Exit() => exit?.Invoke();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 子机回调停止_根操作保留请求并退出整树(bool inEnter)
    {
        var root = new HierarchicalStateMachine();
        var parent = new State();
        var child = new State(enter: inEnter ? root.Stop : null, process: inEnter ? null : root.Stop);
        var sub = new HierarchicalStateMachine().AddState(child);
        root.AddState(parent).AttachSubMachine(parent, sub);
        root.AttachSubMachine(parent, sub); // 相同挂载幂等
        var events = 0;
        root.OnStateChanged += (_, _) => events++;
        root.Start();
        if (!inEnter) root.Process(0.1);
        Assert.False(root.IsRunning);
        Assert.False(sub.IsRunning);
        Assert.Equal(inEnter ? 0 : 1, events);
    }

    [Fact]
    public void 子机处理后_父层条件仍受重入保护()
    {
        var root = new HierarchicalStateMachine();
        var parent = new State();
        var next = new State();
        root.AddState(parent).AddState(next)
            .AttachSubMachine(parent, new HierarchicalStateMachine().AddState(new State()))
            .AddTransition(parent, next, new BoolCondition(() =>
            {
                Assert.Throws<InvalidOperationException>(root.Start);
                root.Stop();
                return false;
            }));
        root.Start();
        root.Process(0.1);
        Assert.False(root.IsRunning);
    }

    [Fact]
    public void 子机与父机清理均抛错_所有活动状态仍被释放()
    {
        var root = new HierarchicalStateMachine();
        var original = new InvalidOperationException("Process failed.");
        var log = new List<string>();
        var parent = new State(exit: () => { log.Add("parent"); throw new Exception("Parent cleanup failed."); });
        var child = new State(process: () => throw original,
            exit: () => { log.Add("child"); throw new Exception("Child cleanup failed."); });
        var sub = new HierarchicalStateMachine().AddState(child);
        root.AddState(parent).AttachSubMachine(parent, sub);
        root.Start();
        var error = Assert.Throws<AggregateException>(() => root.Process(0.1));
        Assert.Same(original, error.InnerExceptions[0]);
        Assert.Equal(new[] { "child", "parent" }, log);
        Assert.False(root.IsRunning);
        Assert.False(sub.IsRunning);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 完成通知前结束旧捕获_允许回调开始下一个会话(bool unchanged)
    {
        var store = new InputBindingStore(new InputBindingSnapshot([
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(65)]),
            new InputActionBinding("fire", [InputBindingDescriptorFactory.ForKey(66)]),
        ]));
        var service = new InputRebindService(store, ["jump", "fire"]);
        var idleDuringEvent = false;
        service.RebindCompleted += (_, _, _) =>
        {
            idleDuringEvent = !service.IsCapturing;
            service.BeginCapture("fire", InputDeviceKind.KeyboardMouse);
        };
        service.BeginCapture("jump", InputDeviceKind.KeyboardMouse);
        var result = service.TryCapture(InputBindingDescriptorFactory.ForKey(unchanged ? 65 : 67));
        Assert.Equal(unchanged ? RebindOutcome.Unchanged : RebindOutcome.Applied, result.Outcome);
        Assert.True(idleDuringEvent);
        Assert.Equal("fire", service.CapturingAction);
    }
}
