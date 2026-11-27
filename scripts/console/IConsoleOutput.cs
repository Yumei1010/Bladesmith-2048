namespace Bladesmith2048.scripts.console;

/// <summary>控制台输出接口，由 Host 实现，内核不依赖 Godot。</summary>
public interface IConsoleOutput
{
    /// <summary>写入一行普通输出。</summary>
    void WriteLine(string text);

    /// <summary>写入一行错误输出。</summary>
    void WriteError(string text);

    /// <summary>清空输出。</summary>
    void Clear();
}
