namespace Bladesmith2048.Tests.research.cqrs;

/// <summary>
///     高度原子化 CQRS 的进程内行为实验（GFramework.Core 0.7.1）。
/// </summary>
/// <remarks>
///     历史框架基础观测（GFramework.Core 0.7.1）：验证原生 dispatcher 不提供跨顶层命令自动串行化与自动回滚。
///     现行生产契约已在业务层通过 <c>OperationGate</c> 与写前 Memento 补齐并发串行与异常自动回滚
///     （详见 <c>ExecutionKernelTests</c>、<c>ChessboardClosedLoopTests</c> 与 <c>SettingsClosedLoopTests</c>）。
///     结论边界：只描述 Core 进程内行为，不覆盖 Godot 主线程保护或原生 UI。
/// </remarks>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class CqrsDispatchResearchTests
{
    [Fact]
    public async Task NestedCommand_AwaitedWrite_IsVisibleToFollowingQuery()
    {
        await using var fixture = CqrsResearchFixture.CreateProbe();
        var model = fixture.Context.GetModel<ProbeModel>()!;
        var gate = new RendezvousGate();
        var outer = fixture.Context.SendCommandAsync(new NestedWriteThenReadCommand { Value = 42, Gate = gate });
        Exception? pending = null;

        try
        {
            // 子写已进入命令体，但被屏障停在落库之前：外层命令必须仍未完成。
            await gate.WaitForEnteredAsync();

            Assert.False(outer.IsCompleted, "嵌套写被屏障停住时，外层命令不应已经完成");
            Assert.Equal(0, model.Value);
            // 屏障窗口内的查询也带超时：若 dispatcher 把查询挂在被停住的命令后面，这里会直接失败而不是挂死。
            Assert.Equal(
                0,
                await fixture.Context.SendQueryAsync(new ProbeValueQuery()).WaitAsync(RendezvousGate.Timeout));
            Assert.DoesNotContain(
                model.Journal,
                static entry => entry.StartsWith("nested-read:", StringComparison.Ordinal));
        }
        catch (Exception ex)
        {
            pending = ex;
            throw;
        }
        finally
        {
            gate.Release();

            try
            {
                await outer.WaitAsync(RendezvousGate.Timeout);
            }
            catch when (pending is not null)
            {
                // 断言失败优先，这里只负责放行并等待已启动的外层命令结束。
            }
        }

        var value = await fixture.Context.SendQueryAsync(new ProbeValueQuery());
        var journal = model.Journal;

        Assert.Equal(42, value);
        Assert.Contains("value:42", journal);
        Assert.Contains("nested-read:42", journal);
        Assert.True(
            journal.ToList().IndexOf("value:42") < journal.ToList().IndexOf("nested-read:42"),
            "嵌套读必须发生在嵌套写完成之后");
    }

    [Fact]
    public async Task TwoTopLevelCommands_CanOverlapAcrossAwaitPoints()
    {
        await using var fixture = CqrsResearchFixture.CreateProbe();
        var model = fixture.Context.GetModel<ProbeModel>()!;
        var gate = new RendezvousGate();
        var started = new List<Task>();
        Exception? pending = null;

        try
        {
            started.Add(fixture.Context.SendCommandAsync(
                new RendezvousIncrementCommand { Name = "A", Gate = gate }));
            await gate.WaitForEnteredAsync();

            started.Add(fixture.Context.SendCommandAsync(
                new RendezvousIncrementCommand { Name = "B", Gate = gate }));

            // 等两次独立到达都发生，而不是在 SendCommandAsync 返回后立刻读 ArrivalCount
            // 猜测第二个命令是否已经真正进入命令体。
            await gate.WaitForBothEnteredAsync();
            Assert.Equal(2, gate.ArrivalCount);

            // 放行前两个顶层命令都停在命令体内：dispatcher 没有把它们串行化。
            Assert.All(started, static task => Assert.False(task.IsCompleted, "屏障放行前顶层命令不应完成"));
        }
        catch (Exception ex)
        {
            pending = ex;
            throw;
        }
        finally
        {
            gate.Release();

            try
            {
                await Task.WhenAll(started).WaitAsync(RendezvousGate.Timeout);
            }
            catch when (pending is not null)
            {
                // 断言失败优先，这里只负责放行并回收已启动的命令。
            }
        }

        var journal = model.Journal.ToList();
        var value = await fixture.Context.SendQueryAsync(new ProbeValueQuery());

        Assert.True(
            journal.IndexOf("B:enter") >= 0 &&
            journal.IndexOf("B:enter") < journal.IndexOf("A:wrote:1"),
            $"B 应在 A 写回前入场，实际日志：{string.Join(" | ", journal)}");

        // 记录交错的可观察后果：若 B 的读也落在 A 写回之前，就是典型的 lost update。
        var readBeforeWrite = journal.IndexOf("B:read:0") >= 0 &&
                              journal.IndexOf("B:read:0") < journal.IndexOf("A:wrote:1");
        Assert.True(readBeforeWrite, $"两个命令都应在 A 写回前读到 0，实际日志：{string.Join(" | ", journal)}");
        Assert.Equal(1, value);
        Assert.Equal(2, journal.Count(static entry => entry.StartsWith("value:", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task FailedSecondStep_DoesNotRollBackFirstWrite_CompensationIsExplicit()
    {
        await using var fixture = CqrsResearchFixture.CreateProbe();

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await fixture.Context.SendCommandAsync(new WriteThenFailCommand { Value = 7 }));

        var afterFailure = await fixture.Context.SendQueryAsync(new ProbeValueQuery());
        var journal = fixture.Context.GetModel<ProbeModel>()!.Journal;

        // 框架没有事务/快照：前一步已落库的写入保留，失败步不会自动撤销它。
        Assert.Equal(7, afterFailure);
        Assert.Contains("value:7", journal);

        // 要恢复一致性，调用方必须显式补偿（不是框架自动回滚）。
        await fixture.Context.SendCommandAsync(new SetProbeValueCommand { Value = 0 });
        Assert.Equal(0, await fixture.Context.SendQueryAsync(new ProbeValueQuery()));
    }
}
