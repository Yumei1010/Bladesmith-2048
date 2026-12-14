using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Abstractions.Query;
using GFramework.Cqrs.Abstractions.Cqrs;

namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     GFramework CQRS 管道追踪行为：在 <c>CqrsRuntime</c> 统一拦截所有顶层与嵌套请求
///     （含经 <c>Legacy*DispatchRequest</c> 桥接的 <c>AbstractAsyncCommand</c>/<c>AbstractAsyncQuery</c>），
///     按规范维护 <see cref="ExecutionTraceScope" /> 并记录 Command 双条 / Query 单条 <c>Trace</c> 日志。
/// </summary>
public sealed class ExecutionTracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo?> _bridgeTargetProperties = new();
    private readonly TraceLoggerAccessor _loggerAccessor;

    public ExecutionTracingBehavior(TraceLoggerAccessor loggerAccessor)
    {
        ArgumentNullException.ThrowIfNull(loggerAccessor);
        _loggerAccessor = loggerAccessor;
    }

    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        var target = UnwrapBridgeTarget(message);
        var isQuery = IsQueryMessage(target);
        var explicitId = (target as IIdentifiableRequest)?.RequestId;

        using var lease = ExecutionTraceScope.Begin(explicitId);
        var operation = target.GetType().Name;
        var summary = target as ITraceSummaryProvider;
        var sw = Stopwatch.StartNew();

        if (!isQuery)
        {
            LogStarted(lease.Scope, operation, summary);
        }

        try
        {
            var response = await next(message, cancellationToken).ConfigureAwait(false);
            sw.Stop();
            LogCompleted(lease.Scope, operation, isQuery, sw.Elapsed.TotalMilliseconds, response, summary);
            return response;
        }
        catch (OperationCanceledException)
        {
            sw.Stop();
            LogTerminal(lease.Scope, operation, isQuery, "canceled", "canceled", sw.Elapsed.TotalMilliseconds, null);
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            LogTerminal(
                lease.Scope,
                operation,
                isQuery,
                "failed",
                "failed",
                sw.Elapsed.TotalMilliseconds,
                ex.GetType().Name);
            throw;
        }
    }

    private static object UnwrapBridgeTarget(TRequest message)
    {
        // GFramework.Core.Cqrs.Legacy*DispatchRequest 经 Target / Command 属性封装原始实例
        var prop = _bridgeTargetProperties.GetOrAdd(
            message.GetType(),
            static type => type.GetProperty("Target") ?? type.GetProperty("Command") ?? type.GetProperty("Query"));
        return prop?.GetValue(message) ?? message;
    }

    private static bool IsQueryMessage(object target)
    {
        var type = target.GetType();
        foreach (var iface in type.GetInterfaces())
        {
            if (!iface.IsGenericType)
            {
                continue;
            }

            var def = iface.GetGenericTypeDefinition();
            if (def == typeof(IAsyncQuery<>) ||
                def == typeof(IQuery<>) ||
                def == typeof(GFramework.Cqrs.Abstractions.Cqrs.Query.IQuery<>))
            {
                return true;
            }
        }

        return false;
    }

    private void LogStarted(ExecutionTraceScope scope, string operation, ITraceSummaryProvider? summary)
    {
        var logger = _loggerAccessor.GetLogger();
        if (!logger.IsTraceEnabled())
        {
            return;
        }

        var fields = BuildBaseFields(scope, operation, "started");
        AppendSummary(fields, summary?.GetInputSummary());
        WriteStructured(logger, "Command started.", fields);
    }

    private void LogCompleted(
        ExecutionTraceScope scope,
        string operation,
        bool isQuery,
        double durationMs,
        object? result,
        ITraceSummaryProvider? summary)
    {
        var logger = _loggerAccessor.GetLogger();
        if (!logger.IsTraceEnabled())
        {
            return;
        }

        var (outcome, reason) = ResolveOutcome(result);
        var fields = BuildBaseFields(scope, operation, "completed");
        fields.Add(("outcome", outcome));
        fields.Add(("durationMs", Math.Round(durationMs, 3)));
        if (!string.IsNullOrEmpty(reason))
        {
            fields.Add(("reason", reason));
        }

        if (isQuery)
        {
            AppendSummary(fields, summary?.GetInputSummary());
        }

        AppendSummary(fields, summary?.GetResultSummary(result));
        WriteStructured(logger, isQuery ? "Query completed." : "Command completed.", fields);
    }

    private void LogTerminal(
        ExecutionTraceScope scope,
        string operation,
        bool isQuery,
        string phase,
        string outcome,
        double durationMs,
        string? errorType)
    {
        var logger = _loggerAccessor.GetLogger();
        if (!logger.IsTraceEnabled())
        {
            return;
        }

        var fields = BuildBaseFields(scope, operation, phase);
        fields.Add(("outcome", outcome));
        fields.Add(("durationMs", Math.Round(durationMs, 3)));
        if (!string.IsNullOrEmpty(errorType))
        {
            fields.Add(("errorType", errorType));
        }

        WriteStructured(logger, isQuery ? $"Query {phase}." : $"Command {phase}.", fields);
    }

    private static List<(string Key, object? Value)> BuildBaseFields(
        ExecutionTraceScope scope,
        string operation,
        string phase)
    {
        var fields = new List<(string Key, object? Value)>(8)
        {
            ("requestId", scope.RequestId),
            ("stepId", scope.StepId),
            ("operation", operation),
            ("phase", phase)
        };

        if (scope.ParentStepId is not null)
        {
            fields.Add(("parentStepId", scope.ParentStepId));
        }

        return fields;
    }

    private static (string Outcome, string? Reason) ResolveOutcome(object? result)
    {
        if (result is OperationResult op)
        {
            var outcome = op.Outcome switch
            {
                OperationOutcome.Applied => "applied",
                OperationOutcome.NoChange => "no_change",
                OperationOutcome.Rejected => "rejected",
                OperationOutcome.Canceled => "canceled",
                OperationOutcome.Failed => "failed",
                _ => "applied"
            };
            return (outcome, op.Reason);
        }

        return ("applied", null);
    }

    private static void AppendSummary(
        List<(string Key, object? Value)> fields,
        IReadOnlyDictionary<string, object?>? extra)
    {
        if (extra is null)
        {
            return;
        }

        foreach (var pair in extra)
        {
            if (pair.Value is not null)
            {
                fields.Add((pair.Key, pair.Value));
            }
        }
    }

    private static void WriteStructured(ILogger logger, string message, List<(string Key, object? Value)> fields)
    {
        if (logger is IStructuredLogger structured)
        {
            structured.Log(LogLevel.Trace, message, fields.ToArray());
            return;
        }

        logger.Trace(message);
    }
}
