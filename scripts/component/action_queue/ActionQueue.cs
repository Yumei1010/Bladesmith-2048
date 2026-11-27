using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Bladesmith2048.scripts.component.action_queue;

/// <summary>
///     串行执行异步步骤：前一步完成才执行下一步；一步失败即中止本轮，未开始步骤取消。
/// </summary>
/// <remarks>
///     <para>零 Godot / GFramework 依赖，允许跨线程入队；HSM 等单线程组件不适用本队列的并发面。</para>
    ///     <para>每次 <see cref="Enqueue" /> 返回该步骤自己的完成任务：步骤抛错时保留原始异常，
///     本轮剩余未开始步骤取消；<see cref="WaitUntilIdleAsync" /> 表示「加入等待时所在运行轮次」的结束，
///     不追溯历史轮次的结果。步骤主动取消时，本项与剩余项以取消结算，本轮等待者取消，
///     不触发 <see cref="OnStepFailed" />；取消不会记录为成功。</para>
///     <para>执行权在锁内交接：取不到下一项或失败清空时，都在同一次持锁操作中完成
///     「本轮关闭、运行标记归还、完成源摘取」；用户步骤、调度器、续体与事件处理器都在锁外执行。</para>
/// </remarks>
public sealed class ActionQueue
{
    private readonly Lock _gate = new();
    private readonly Queue<Entry> _pending = new();
    private readonly Func<Func<Task>, Task>? _schedule;
    private readonly Action<Exception>? _observerFailureSink;
    private TaskCompletionSource? _idle;
    private bool _isRunning;

    /// <summary>
    ///     创建队列。
    /// </summary>
    /// <param name="schedule">每一步的调度方式（例如把步骤贴回主线程）；不传则直接调用步骤。</param>
    /// <param name="observerFailureSink">失败观察者自身抛错时的窄诊断出口；不传则写 BCL Trace。</param>
    public ActionQueue(Func<Func<Task>, Task>? schedule = null, Action<Exception>? observerFailureSink = null)
    {
        _schedule = schedule;
        _observerFailureSink = observerFailureSink;
    }

    /// <summary>
    ///     某一步骤执行失败时触发（参数为该步骤抛出的原始异常）。
    /// </summary>
    /// <remarks>
    ///     步骤与本轮结果先完成结算，再逐个通知订阅者；订阅者异常被隔离并进入诊断出口，
    ///     不影响其他订阅者，也不会替换或吞掉步骤本身的异常。步骤主动取消不触发本事件。
    /// </remarks>
    public event Action<Exception>? OnStepFailed;

    /// <summary>队列是否正在执行（有步骤运行中或待执行）。</summary>
    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _isRunning;
            }
        }
    }

    /// <summary>当前待执行步骤数（不含正在执行的）。</summary>
    public int PendingCount
    {
        get
        {
            lock (_gate)
            {
                return _pending.Count;
            }
        }
    }

    /// <summary>是否为空（无待执行且未在运行）。</summary>
    public bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return !_isRunning && _pending.Count == 0;
            }
        }
    }

    /// <summary>
    ///     排入一个异步步骤；队列空闲则立即开始执行，否则等待前序完成。
    /// </summary>
    /// <returns>该步骤自己的完成任务：成功/失败/取消都由此交付，不经过后续的空闲等待。</returns>
    /// <exception cref="ArgumentNullException">当 <paramref name="step" /> 为 <see langword="null" /> 时抛出。</exception>
    public Task Enqueue(Func<Task> step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shouldStart = false;
        lock (_gate)
        {
            _pending.Enqueue(new Entry(step, source));
            if (!_isRunning)
            {
                _isRunning = true;
                _idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                shouldStart = true;
            }
        }

        if (shouldStart)
        {
            _ = RunAsync();
        }

        return source.Task;
    }

    /// <summary>
    ///     清空所有未开始步骤（正在执行的步骤不受影响）。
    /// </summary>
    /// <remarks>被清除的步骤以取消结算；当前步骤完成后本轮按其结果正常收尾。</remarks>
    public void Clear()
    {
        List<Entry> dropped;
        lock (_gate)
        {
            if (_pending.Count == 0)
                return;

            dropped = new List<Entry>(_pending.Count);
            while (_pending.Count > 0)
                dropped.Add(_pending.Dequeue());
        }

        // 锁外结算：清除项取消，但不发送失败事件（取消不是失败）
        foreach (var entry in dropped)
            entry.Source.TrySetCanceled();
    }

    /// <summary>
    ///     等待「加入等待时所在运行轮次」结束。
    /// </summary>
    /// <returns>加入时已空闲则立即成功；否则等本轮收尾——本轮某步骤失败时以该异常失败。</returns>
    /// <remarks>
    ///     不追溯历史轮次；失败轮结束后再等待得到的是新一轮（此刻空闲立即成功）。
    ///     <paramref name="cancellationToken" /> 只取消本等待者，不影响其他等待者与队列执行。
    /// </remarks>
    public async Task WaitUntilIdleAsync(CancellationToken cancellationToken = default)
    {
        Task round;
        lock (_gate)
        {
            if (!_isRunning && _pending.Count == 0)
                return;

            round = (_idle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).Task;
        }

        var waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using (cancellationToken.Register(() => waiter.TrySetCanceled(cancellationToken)))
        {
            var settled = await Task.WhenAny(round, waiter.Task).ConfigureAwait(false);
            if (settled == round)
            {
                // 轮结果传播给等待者（成功 / 原始步骤异常）
                await round.ConfigureAwait(false);
            }
            else
            {
                // 仅本等待者取消；队列与轮任务不受影响
                await waiter.Task.ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    ///     串行取出并执行步骤，直到队列清空、被清空或某一步失败/取消。
    /// </summary>
    private async Task RunAsync()
    {
        while (true)
        {
            Entry? current = null;
            TaskCompletionSource? closingRound = null;
            lock (_gate)
            {
                if (_pending.Count > 0)
                {
                    current = _pending.Dequeue();
                }
                else
                {
                    // 收尾与执行权归还在同一次持锁操作中完成，杜绝
                    // 「PendingCount > 0 且 IsRunning == false 且无人取得执行权」的窗口
                    _isRunning = false;
                    closingRound = _idle;
                    _idle = null;
                }
            }

            if (current is null)
            {
                // 本轮正常收尾：全部已开始步骤成功
                closingRound?.TrySetResult();
                return;
            }

            var step = current.Value;

            Task running;
            try
            {
                running = _schedule is null ? step.Step() : _schedule(step.Step);
                await running.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                FinalizeRoundAfterFailure(step, exception);
                return;
            }

            step.Source.TrySetResult();
        }
    }

    /// <summary>一步失败或取消：同临界区摘取剩余项并关闭本轮，锁外按失败/取消分别结算并通知。</summary>
    private void FinalizeRoundAfterFailure(Entry current, Exception exception)
    {
        List<Entry> dropped;
        TaskCompletionSource? closingRound;
        lock (_gate)
        {
            dropped = new List<Entry>(_pending.Count);
            while (_pending.Count > 0)
                dropped.Add(_pending.Dequeue());

            _isRunning = false;
            closingRound = _idle;
            _idle = null;
        }

        if (exception is OperationCanceledException)
        {
            // 主动取消：本项与剩余项以取消结算，本轮等待者取消；不发送失败事件
            current.Source.TrySetCanceled();
            foreach (var entry in dropped)
                entry.Source.TrySetCanceled();

            closingRound?.TrySetCanceled();
            return;
        }

        // 失败：本项保留原始异常；剩余项取消；本轮等待者以原步骤异常失败；随后再通知观察者
        current.Source.TrySetException(exception);
        foreach (var entry in dropped)
            entry.Source.TrySetCanceled();

        closingRound?.TrySetException(exception);
        NotifyFailure(exception);
    }

    /// <summary>逐个通知失败订阅者；单个订阅者异常被隔离进诊断出口，不替换原步骤异常。</summary>
    private void NotifyFailure(Exception failure)
    {
        var handlers = OnStepFailed;
        if (handlers is null)
            return;

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<Exception>)handler)(failure);
            }
            catch (Exception observerError)
            {
                ReportObserverFailure(observerError);
            }
        }
    }

    /// <summary>观察者异常进入窄诊断出口；诊断出口自身失败也不得让队列悬挂。</summary>
    private void ReportObserverFailure(Exception observerError)
    {
        try
        {
            if (_observerFailureSink is not null)
            {
                _observerFailureSink(observerError);
            }
            else
            {
                Trace.TraceError("ActionQueue: OnStepFailed observer threw: {0}", observerError);
            }
        }
        catch (Exception sinkError)
        {
            Trace.TraceError("ActionQueue: failure observer sink threw: {0}", sinkError);
        }
    }

    /// <summary>一次入队的工作项：步骤委托与该步骤专属的结果源。</summary>
    private readonly record struct Entry(Func<Task> Step, TaskCompletionSource Source);
}
