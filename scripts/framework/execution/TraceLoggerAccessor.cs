using GFramework.Core.Abstractions.Logging;

namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     追踪日志器访问器：供 DI 开放泛型 <see cref="ExecutionTracingBehavior{TRequest, TResponse}" /> 注入。
/// </summary>
public sealed class TraceLoggerAccessor
{
    private readonly Func<ILogger> _factory;

    public TraceLoggerAccessor(Func<ILogger>? factory = null)
    {
        _factory = factory ??
                   (() => LoggerFactoryResolver.Provider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory));
    }

    public ILogger GetLogger() => _factory();
}
