using GFramework.Core.Abstractions.Logging;

namespace Bladesmith2048.scripts.framework.logging;

/// <summary>
///     Appender 级动态过滤器：让控制台与会话文件各自独立过滤日志级别，
///     且在运行时调级时立即影响 <c>CachedLoggerFactory</c> 已缓存的日志器。
/// </summary>
public sealed class FilteringLogAppender : ILogAppender, IDisposable
{
    private readonly ILogAppender _inner;
    private readonly string? _traceAllowedCategoryPrefix;
    private volatile int _minLevel;

    public FilteringLogAppender(
        ILogAppender inner,
        LogLevel minLevel,
        string? traceAllowedCategoryPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
        _minLevel = (int)minLevel;
        _traceAllowedCategoryPrefix = traceAllowedCategoryPrefix;
    }

    public LogLevel MinLevel
    {
        get => (LogLevel)_minLevel;
        set => _minLevel = (int)value;
    }

    public void Append(LogEntry entry)
    {
        if (!ShouldEmit(entry))
        {
            return;
        }

        _inner.Append(entry);
    }

    public void Flush() => _inner.Flush();

    public void Dispose()
    {
        if (_inner is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private bool ShouldEmit(LogEntry entry)
    {
        if (entry.Level >= (LogLevel)_minLevel)
        {
            return true;
        }

        if (entry.Level == LogLevel.Trace &&
            !string.IsNullOrEmpty(_traceAllowedCategoryPrefix) &&
            entry.LoggerName.StartsWith(_traceAllowedCategoryPrefix, StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }
}
