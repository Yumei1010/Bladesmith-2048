using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.console;

/// <summary>命令执行上下文。</summary>
/// <param name="Service">控制台命令服务，供 help 等命令读取命令清单。</param>
/// <param name="Architecture">架构上下文，命令通过它走 CQRS。</param>
/// <param name="Output">控制台输出。</param>
public sealed class ConsoleCommandContext(
    IConsoleCommandService service,
    IArchitectureContext architecture,
    IConsoleOutput output)
{
    /// <summary>控制台命令服务。</summary>
    public IConsoleCommandService Service { get; } = service;

    /// <summary>架构上下文。</summary>
    public IArchitectureContext Architecture { get; } = architecture;

    /// <summary>控制台输出。</summary>
    public IConsoleOutput Output { get; } = output;
}
