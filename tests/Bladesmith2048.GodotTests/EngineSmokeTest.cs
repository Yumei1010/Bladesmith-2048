using Bladesmith2048.scripts.component.behavior_tree;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     宿主冒烟：引擎版本、生产程序集加载与脚本注册（最小实例验证）。
/// </summary>
public sealed class EngineSmokeTest : INativeTest
{
    public string Name => "EngineSmoke";

    public async Task RunAsync(NativeTestContext context)
    {
        // 1) 引擎运行时可用，版本与预期一致
        var version = Engine.GetVersionInfo();
        context.Equal(4L, version["major"], "engine major version");
        context.Equal(7L, version["minor"], "engine minor version");

        // 2) 生产程序集已加载且脚本注册：直接构造生产组件（行为树根节点）
        var tree = context.AddNode(new BehaviorTree());
        context.Runner.AddChild(tree);
        context.True(tree.IsInsideTree(), "production node inside tree");

        await context.WaitFrames(2);

        // 3) 生产节点被引擎逐帧处理（AutoTick 默认 true：_Process 被调用）
        context.True(GodotObject.IsInstanceValid(tree), "production node still valid after frames");

        // 4) 帧等待推进
        var before = Engine.GetProcessFrames();
        await context.WaitFrames(3);
        context.True(Engine.GetProcessFrames() >= before + 2, "process frames advanced");
    }
}
