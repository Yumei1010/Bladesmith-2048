namespace Bladesmith2048.GodotTests;

using Godot;

/// <summary>
///     宿主计时机制：显式等待时间与墙钟看门狗解耦验证。
/// </summary>
public sealed class TimingSmokeTest : INativeTest
{
    public string Name => "TimingSmoke";

    public async Task RunAsync(NativeTestContext context)
    {
        // headless 下引擎计时与墙钟脱钩：只验证计时路径可完成且不悬挂
        //（完成性由本方法正常返回体现，超时由用例看门狗兜底；帧数断言存在竞态不作要求）
        await context.WaitSeconds(0.1);

        // 墙钟等待路径可用（默认 timescale=1，只验证不受缩放的等待本身可完成）
        await context.WaitWallSeconds(0.05);
    }
}
