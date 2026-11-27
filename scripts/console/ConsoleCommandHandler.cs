using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.console;

/// <summary>
///     控制台命令行为基类；YAML 中的 handler id 映射到具体子类。
/// </summary>
public abstract class ConsoleCommandHandler
{
    /// <summary>执行命令。</summary>
    public abstract ValueTask<ConsoleCommandResult> ExecuteAsync(
        ConsoleCommandContext context,
        IReadOnlyList<string> args);

    /// <summary>
    ///     返回当前参数的补全候选；默认不提供参数补全。
    /// </summary>
    public virtual IReadOnlyList<string> SuggestArguments(
        IArchitectureContext architecture,
        IReadOnlyList<string> args,
        string prefix) => [];
}
