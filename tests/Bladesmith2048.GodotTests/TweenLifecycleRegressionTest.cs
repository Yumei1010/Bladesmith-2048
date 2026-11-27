using Bladesmith2048.scripts.component.tween_tree;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>审阅回归：嵌套目标和无属性片段退出均必须结算播放。</summary>
public sealed class TweenLifecycleRegressionTest : INativeTest
{
    public string Name => "TweenLifecycle.Review";

    public async Task RunAsync(NativeTestContext context)
    {
        context.Throws<ArgumentException>(() =>
            Bladesmith2048.scripts.framework.input.GodotInputEventBindingAdapter.CreateEvent(
                Bladesmith2048.scripts.component.input_rebind.InputBindingDescriptorFactory.ForKey(int.MaxValue)),
            "invalid key rejected before mutation");
        context.Throws<ArgumentException>(() =>
            Bladesmith2048.scripts.framework.input.GodotInputEventBindingAdapter.CreateEvent(
                Bladesmith2048.scripts.component.input_rebind.InputBindingDescriptorFactory.ForGamepadButton(99999)),
            "invalid gamepad button rejected before mutation");
        var target = context.AddNode(new Node2D { Name = "NestedReviewTarget" });
        context.Runner.AddChild(target);
        var tree = context.AddNode(new TweenTree());
        context.Runner.AddChild(tree);
        var sequence = new TweenSequenceNode();
        tree.AddChild(sequence);
        sequence.AddChild(new TweenPropertyNode
        {
            TargetNode = new NodePath("../../../NestedReviewTarget"),
            Property = "position", TargetValue = new Vector2(100, 0), Duration = 10,
        });
        var nested = tree.Play();
        await context.WaitFrames(2);
        target.Free();
        await RequireSettled(context, nested, "nested target exit");
        context.Equal(TweenPlaybackOutcome.Failed, (await nested.Completion).Outcome, "nested target failed");

        var intervalTree = context.AddNode(new TweenTree());
        context.Runner.AddChild(intervalTree);
        var interval = new TweenIntervalNode { Duration = 10 };
        intervalTree.AddChild(interval);
        var fragment = intervalTree.Play();
        await context.WaitFrames(2);
        interval.Free();
        await RequireSettled(context, fragment, "interval fragment exit");
        context.Equal(TweenPlaybackOutcome.Failed, (await fragment.Completion).Outcome, "fragment failed");

        var nilTree = context.AddNode(new TweenTree());
        context.Runner.AddChild(nilTree);
        nilTree.AddChild(new TweenPropertyNode
        {
            TargetNode = new NodePath("../.."), Property = "process_priority", Duration = 0,
        });
        var nil = nilTree.Play();
        await RequireSettled(context, nil, "nil value rejected");
        context.Equal(TweenPlaybackOutcome.Failed, (await nil.Completion).Outcome, "nil value failed");
    }

    private static async Task RequireSettled(NativeTestContext context, TweenPlayback playback, string what)
    {
        for (var i = 0; i < 12 && !playback.Completion.IsCompleted; i++)
            await context.WaitFrames(1);
        context.True(playback.Completion.IsCompleted, what, "playback remained pending");
    }
}
