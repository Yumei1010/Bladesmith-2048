using System.Threading;

namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     跨异步流传播的 CQRS 追踪上下文，维护 <c>RequestId</c>、<c>StepId</c> 与 <c>ParentStepId</c>。
/// </summary>
public sealed class ExecutionTraceScope
{
    public const string TraceLoggerCategory = "Cqrs.Trace";

    private static readonly AsyncLocal<ExecutionTraceScope?> _current = new();
    private static long _requestSequence;

    private readonly Counter _stepCounter;

    private ExecutionTraceScope(string requestId, string stepId, string? parentStepId, Counter stepCounter)
    {
        RequestId = requestId;
        StepId = stepId;
        ParentStepId = parentStepId;
        _stepCounter = stepCounter;
    }

    /// <summary>当前异步执行流的追踪作用域；未在受管执行器内时为 null。</summary>
    public static ExecutionTraceScope? Current => _current.Value;

    /// <summary>当前请求标识；若未处于追踪作用域内返回 null。</summary>
    public static string? CurrentRequestId => _current.Value?.RequestId;

    public string RequestId { get; }

    public string StepId { get; }

    public string? ParentStepId { get; }

    /// <summary>分配一个进程内唯一的请求标识（供 UI 发起端与执行器共用）。</summary>
    public static string NewRequestId()
    {
        var seq = Interlocked.Increment(ref _requestSequence);
        return $"req-{seq}";
    }

    /// <summary>
    ///     开启新的步骤作用域：外层无作用域时创建根请求，否则继承外层 <c>RequestId</c> 并记录父步骤。
    /// </summary>
    public static Lease Begin(string? explicitRequestId = null)
    {
        var parent = _current.Value;
        ExecutionTraceScope next;

        if (parent is null)
        {
            var requestId = string.IsNullOrWhiteSpace(explicitRequestId)
                ? NewRequestId()
                : explicitRequestId;
            var counter = new Counter();
            next = new ExecutionTraceScope(requestId, counter.Next(), null, counter);
        }
        else
        {
            next = new ExecutionTraceScope(
                parent.RequestId,
                parent._stepCounter.Next(),
                parent.StepId,
                parent._stepCounter);
        }

        _current.Value = next;
        return new Lease(parent, next);
    }

    public readonly struct Lease : IDisposable
    {
        private readonly ExecutionTraceScope? _previous;

        public Lease(ExecutionTraceScope? previous, ExecutionTraceScope scope)
        {
            _previous = previous;
            Scope = scope;
        }

        public ExecutionTraceScope Scope { get; }

        public void Dispose()
        {
            _current.Value = _previous;
        }
    }

    private sealed class Counter
    {
        private int _value;

        public string Next() => Interlocked.Increment(ref _value).ToString();
    }
}
