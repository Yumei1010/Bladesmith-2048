#pragma warning disable MA0048 // 测试夹具：在同一测试文件内组织最小探针命令与查询
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.logging;
using Bladesmith2048.Tests.research.cqrs;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Command;
using GFramework.Core.Extensions;
using GFramework.Core.Query;

namespace Bladesmith2048.Tests;

/// <summary>
///     执行内核闭环验证：证实 GFramework 0.7.1 的 DI 覆盖能无侵入接管所有顶层与嵌套 Command/Query，
///     以及 <see cref="OperationGate" /> 串行排队、防嵌套自锁与禁重入顶层入口契约。
/// </summary>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class ExecutionKernelTests
{
    [Fact]
    public async Task TracingExecutors_自动贯穿嵌套Command与Query并严格遵守Command双记Query单记()
    {
        var entries = new List<LogEntry>();
        using var logProvider = new SessionFileLoggerFactoryProvider(new CaptureAppender(entries))
        {
            MinLevel = LogLevel.Trace
        };

        var traceLogger = logProvider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory);
        Assert.True(traceLogger.IsTraceEnabled(), "Trace logger must report IsTraceEnabled=true");

        var bus = new ChannelEventBus();
        var arch = ResearchArchitecture.Create(
            static a => a.RegisterModel(new ProbeModel()),
            services => services.AddExecutionPipeline(bus, () => traceLogger));

        arch.Initialize();
        try
        {
            await arch.Context.SendCommandAsync(new TraceRootCommand("req-custom-42", 99));
        }
        finally
        {
            await arch.DestroyAsync();
        }

        AssertTraceTree(entries);
    }

    private static void AssertTraceTree(List<LogEntry> entries)
    {
        // step 1: TraceRootCommand (started + completed) -> 2 条
        //   step 2: TraceChildWriteCommand (started + completed, parentStepId=1) -> 2 条
        //   step 3: TraceReadValueQuery (completed only, parentStepId=1) -> 1 条
        Assert.Equal(5, entries.Count);
        Assert.All(entries, static e =>
        {
            Assert.Equal(LogLevel.Trace, e.Level);
            Assert.Equal(ExecutionTraceScope.TraceLoggerCategory, e.LoggerName);
            Assert.Equal("req-custom-42", e.GetAllProperties()["requestId"]);
        });

        var rootStarted = entries[0].GetAllProperties();
        Assert.Equal("TraceRootCommand", rootStarted["operation"]);
        Assert.Equal("1", rootStarted["stepId"]);
        Assert.Equal("started", rootStarted["phase"]);
        Assert.False(rootStarted.ContainsKey("parentStepId"));

        var childStarted = entries[1].GetAllProperties();
        Assert.Equal("TraceChildWriteCommand", childStarted["operation"]);
        Assert.Equal("2", childStarted["stepId"]);
        Assert.Equal("1", childStarted["parentStepId"]);
        Assert.Equal("started", childStarted["phase"]);
        Assert.Equal(99, childStarted["targetValue"]);

        var childCompleted = entries[2].GetAllProperties();
        Assert.Equal("2", childCompleted["stepId"]);
        Assert.Equal("completed", childCompleted["phase"]);
        Assert.Equal("applied", childCompleted["outcome"]);

        var queryCompleted = entries[3].GetAllProperties();
        Assert.Equal("TraceReadValueQuery", queryCompleted["operation"]);
        Assert.Equal("3", queryCompleted["stepId"]);
        Assert.Equal("1", queryCompleted["parentStepId"]);
        Assert.Equal("completed", queryCompleted["phase"]);
        Assert.Equal(99, queryCompleted["value"]);

        var rootCompleted = entries[4].GetAllProperties();
        Assert.Equal("TraceRootCommand", rootCompleted["operation"]);
        Assert.Equal("1", rootCompleted["stepId"]);
        Assert.Equal("completed", rootCompleted["phase"]);
        Assert.Equal("applied", rootCompleted["outcome"]);
    }

    [Fact]
    public async Task OperationGate_串行排队且绝不交错()
    {
        using var gate = new OperationGate("test-board");
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();

        var first = gate.ExecuteAsync(async _ =>
        {
            order.Add("A-start");
            firstEntered.TrySetResult();
            await releaseFirst.Task.WaitAsync(TimeSpan.FromSeconds(5));
            order.Add("A-end");
        });

        await firstEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var second = gate.ExecuteAsync(_ =>
        {
            order.Add("B-run");
            return Task.CompletedTask;
        });

        Assert.False(second.IsCompleted);

        releaseFirst.TrySetResult();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(new[] { "A-start", "A-end", "B-run" }, order);
    }

    [Fact]
    public async Task OperationGate_门内误重入顶层入口立即抛InvalidOperationException()
    {
        using var gate = new OperationGate("test-board");

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await gate.ExecuteAsync(async _ =>
            {
                Assert.True(gate.IsHeldByCurrentFlow);
                await gate.ExecuteAsync(_ => Task.CompletedTask);
            });
        });

        // 异常退出后锁必须已正确释放，后续请求可正常进入
        var ok = await gate.ExecuteAsync(_ => Task.FromResult(123));
        Assert.Equal(123, ok);
        Assert.False(gate.IsHeldByCurrentFlow);
    }

    [Fact]
    public async Task OperationGate_排队前收到取消立即中止且不阻塞后续请求()
    {
        using var gate = new OperationGate("test-board");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var holder = gate.ExecuteAsync(async _ =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(TimeSpan.FromSeconds(5));
        });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await gate.ExecuteAsync(_ => Task.CompletedTask, cts.Token));

        release.TrySetResult();
        await holder.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(7, await gate.ExecuteAsync(_ => Task.FromResult(7)));
    }

    private sealed class CaptureAppender(List<LogEntry> sink) : ILogAppender
    {
        public void Append(LogEntry entry) => sink.Add(entry);

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class TraceRootCommand(string requestId, int value)
        : AbstractAsyncCommand, IIdentifiableRequest
    {
        public string RequestId { get; } = requestId;

        protected override async Task OnExecuteAsync()
        {
            await this.SendCommandAsync(new TraceChildWriteCommand(value)).ConfigureAwait(false);
            var read = await this.SendQueryAsync(new TraceReadValueQuery()).ConfigureAwait(false);
            Assert.Equal(value, read);
        }
    }

    private sealed class TraceChildWriteCommand(int value)
        : AbstractAsyncCommand, ITraceSummaryProvider
    {
        public IReadOnlyDictionary<string, object?> GetInputSummary() =>
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["targetValue"] = value };

        protected override Task OnExecuteAsync()
        {
            this.GetModel<ProbeModel>()!.WriteValue(value);
            return Task.CompletedTask;
        }
    }

    private sealed class TraceReadValueQuery : AbstractAsyncQuery<int>, ITraceSummaryProvider
    {
        public IReadOnlyDictionary<string, object?> GetResultSummary(object? result) =>
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["value"] = result };

        protected override Task<int> OnDoAsync() =>
            Task.FromResult(this.GetModel<ProbeModel>()!.Value);
    }
}
