using System.Reflection;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     原生测试宿主根节点：逐个执行用例并给出退出码（全部通过 0，任一失败/超时非 0）。
/// </summary>
/// <remarks>
///     <para>用例通过反射发现（当前程序集中实现 <see cref="INativeTest" /> 的非抽象类型，按类型名排序）。</para>
///     <para>每个用例独立看门狗：超时未完成即判失败，防止悬挂；运行器自身异常不会被日志吞掉再报成功
///     ——任何未预期异常都以失败用例记录并保证非 0 退出码。</para>
///     <para>用例结束后统一清理登记的节点；用例间不共享场景残留。</para>
/// </remarks>
public partial class NativeTestRunner : Node
{
    private const double CaseTimeoutSeconds = 30;

    /// <summary>宿主启动：逐用例执行，结束后按结果退出。</summary>
    public override void _Ready()
    {
        // _Ready 不允许 async：用独立任务承载，异常全程收口
        _ = RunAllAsync();
    }

    private async Task RunAllAsync()
    {
        PrintEngineInfo();

        var tests = DiscoverTests();
        var results = new List<(string Name, bool Passed, string Detail)>(tests.Count);

        foreach (var test in tests)
        {
            var context = new NativeTestContext(this);
            try
            {
                var runTask = test.RunAsync(context);
                var timeoutTask = DelaySeconds(CaseTimeoutSeconds);
                var winner = await Task.WhenAny(runTask, timeoutTask);

                if (winner != runTask)
                    throw new TimeoutException($"The test case timed out after {CaseTimeoutSeconds} seconds.");

                await runTask;   // 传播用例内异常
                results.Add((test.Name, true, string.Empty));
                GD.Print($"[PASS] {test.Name}");
            }
            catch (Exception error)
            {
                var detail = error.ToString();
                results.Add((test.Name, false, detail));
                GD.PrintErr($"[FAIL] {test.Name}: {detail}");
            }
            finally
            {
                context.Cleanup();
            }
        }

        var failed = results.Count(static result => !result.Passed);
        GD.Print($"[SUMMARY] {results.Count - failed}/{results.Count} passed, {failed} failed");
        foreach (var (name, passed, detail) in results)
        {
            if (!passed && detail.Length == 0)
                GD.PrintErr($"[FAIL] {name}: (no detail)");
        }

        // 退出码非 0 即整体失败；任何路径都不会把异常吞成成功
        GetTree().Quit(failed == 0 ? 0 : 1);
    }

    /// <summary>打印引擎与程序集版本，作为原生验收的环境记录。</summary>
    private static void PrintEngineInfo()
    {
        var version = Engine.GetVersionInfo();
        GD.Print(
            $"[ENGINE] Godot {version["major"]}.{version["minor"]}.{version["patch"]}-{version["status"]} (mono), " +
            $"assembly: {Assembly.GetExecutingAssembly().GetName().Name} " +
            $"{Assembly.GetExecutingAssembly().GetName().Version}");
    }

    /// <summary>发现当前程序集中的用例类型（非抽象、实现 <see cref="INativeTest" />，按类型名排序）。</summary>
    private static List<INativeTest> DiscoverTests()
    {
        return typeof(INativeTest).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(INativeTest).IsAssignableFrom(type))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .Select(type => (INativeTest)Activator.CreateInstance(type)!)
            .ToList();
    }

    /// <summary>独立墙钟计时任务（看门狗），与用例等待机制解耦。</summary>
    private Task DelaySeconds(double seconds)
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timer = GetTree().CreateTimer(seconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        timer.Timeout += () => source.TrySetResult();
        return source.Task;
    }
}
