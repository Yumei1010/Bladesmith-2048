using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.module;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Environment;
using GFramework.Godot.Architectures;
using Microsoft.Extensions.DependencyInjection;

namespace Bladesmith2048.scripts.core;

/// <summary>
///     架构装配：严格单调的模块安装顺序 + 频段事件总线与 CQRS 公共追踪执行器。
/// </summary>
public sealed class GameArchitecture(IArchitectureConfiguration configuration, IEnvironment environment)
    : AbstractArchitecture(configuration, environment)
{
    public IArchitectureConfiguration Configuration { get; } = configuration;

    /// <summary>
    ///     覆盖框架默认事件总线与 CQRS 执行器，统一提供频段隔离与原子步骤追踪。
    /// </summary>
    public override Action<IServiceCollection>? Configurator =>
        services =>
        {
            var bus = new ChannelEventBus();
            services.AddExecutionPipeline(bus);
        };

    /// <summary>
    ///     单调安装顺序：Utility → Config → Infrastructure → Model → System → State。
    /// </summary>
    protected override void InstallModules()
    {
        InstallModule(new UtilityModule());
        InstallModule(new ConfigModule());
        InstallModule(new InfrastructureModule());
        InstallModule(new ModelModule());
        InstallModule(new SystemModule());
        InstallModule(new StateModule());
    }
}
