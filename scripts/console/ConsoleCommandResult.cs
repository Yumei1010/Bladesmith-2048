namespace Bladesmith2048.scripts.console;

/// <summary>一条控制台命令的执行结果。</summary>
/// <param name="Success">是否成功。</param>
/// <param name="Message">可选的返回文本；为 null 时由 handler 自行写入输出。</param>
public readonly record struct ConsoleCommandResult(bool Success, string? Message)
{
    /// <summary>成功。</summary>
    public static ConsoleCommandResult Ok(string? message = null) => new(true, message);

    /// <summary>失败。</summary>
    public static ConsoleCommandResult Fail(string message) => new(false, message);
}
