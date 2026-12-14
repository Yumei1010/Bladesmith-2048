using Bladesmith2048.scripts.framework.events;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.Logging;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     统一的架构容器扩展：装配频段事件总线与 CQRS 公共追踪管道（<see cref="ExecutionTracingBehavior{TRequest, TResponse}" />）。
/// </summary>
/// <remarks>
///     实测验证（GFramework 0.7.1）：<c>CommandExecutor</c> 与 <c>AsyncQueryExecutor</c> 均自动经
///     <c>CqrsRuntime</c> 桥接调度，注册开放泛型 <see cref="IPipelineBehavior{TRequest, TResponse}" />
///     即可无侵入拦截全部顶层与嵌套 Command/Query。
/// </remarks>
public static class ExecutionServiceRegistration
{
    public static void AddExecutionPipeline(
        this IServiceCollection services,
        ChannelEventBus eventBus,
        Func<ILogger>? traceLoggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(eventBus);

        services.RemoveAll<IEventBus>();
        services.AddSingleton(eventBus);
        services.AddSingleton<IEventBus>(eventBus);

        services.RemoveAll<TraceLoggerAccessor>();
        services.AddSingleton(new TraceLoggerAccessor(traceLoggerFactory));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ExecutionTracingBehavior<,>));
    }
}
