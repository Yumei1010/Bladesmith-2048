namespace Bladesmith2048.scripts.console;

/// <summary>控制台命令服务：注册结果、补全与执行入口。</summary>
public interface IConsoleCommandService
{
    /// <summary>当前已注册的命令。</summary>
    IReadOnlyList<ConsoleCommandDescriptor> Commands { get; }

    /// <summary>根据输入与光标位置返回补全候选。</summary>
    IReadOnlyList<ConsoleSuggestion> Suggest(string input, int caret);

    /// <summary>执行一行命令。</summary>
    ValueTask<ConsoleCommandResult> ExecuteAsync(string input, IConsoleOutput output);
}
