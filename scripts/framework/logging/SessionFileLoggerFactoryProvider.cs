using Bladesmith2048.scripts.framework.execution;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging;
using GFramework.Core.Logging.Appenders;
using GFramework.Core.Logging.Formatters;
using GFramework.Godot.Logging;

namespace Bladesmith2048.scripts.framework.logging;

/// <summary>
///     会话文件日志工厂提供者：Godot 控制台 + JSON 会话文件双路输出，
///     在 Appender 层按环境独立过滤级别并支持运行时动态调级。
/// </summary>
public sealed class SessionFileLoggerFactoryProvider : ILoggerFactoryProvider, IDisposable
{
    private readonly ILogAppender[] _appenders;
    private readonly CachedLoggerFactory _factory;
    private readonly FilteringLogAppender? _consoleFilter;
    private readonly FilteringLogAppender? _fileFilter;

    /// <summary>
    ///     创建默认双路日志提供者：控制台按 Dev=Debug / Release=Info 过滤；
    ///     会话文件常开 CQRS Trace，其他类别按 Dev=Debug / Release=Info，并受单文件容量上限保护。
    /// </summary>
    public SessionFileLoggerFactoryProvider(
        string sessionFilePath,
        bool isDevelopment = true,
        long maxFileBytes = SizeLimitedLogAppender.DefaultMaxFileBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionFilePath);

        var defaultLevel = isDevelopment ? LogLevel.Debug : LogLevel.Info;
        _consoleFilter = new FilteringLogAppender(new GodotLogAppender(), defaultLevel);
        _fileFilter = new FilteringLogAppender(
            new SizeLimitedLogAppender(new FileAppender(sessionFilePath, new JsonLogFormatter()), maxFileBytes),
            defaultLevel,
            ExecutionTraceScope.TraceLoggerCategory);

        _appenders = [_consoleFilter, _fileFilter];
        _factory = new CachedLoggerFactory(new CompositeLoggerFactory(_appenders));
        SessionFilePath = sessionFilePath;
        // 采集端放行 Trace，可见性完全交由双端 Appender 过滤器动态控制
        MinLevel = LogLevel.Trace;
    }

    /// <summary>使用显式输出器集合创建提供者（供测试注入，避免依赖 Godot 输出端）。</summary>
    internal SessionFileLoggerFactoryProvider(params ILogAppender[] appenders)
    {
        ArgumentNullException.ThrowIfNull(appenders);
        if (appenders.Length == 0)
        {
            throw new ArgumentException("At least one appender is required.", nameof(appenders));
        }

        _appenders = appenders;
        _factory = new CachedLoggerFactory(new CompositeLoggerFactory(appenders));
    }

    /// <summary>采集端最低级别；双路构造默认为 <see cref="LogLevel.Trace" />。</summary>
    public LogLevel MinLevel { get; set; } = LogLevel.Info;

    /// <summary>控制台 Appender 的动态最低级别（修改后对已缓存日志器立即生效）。</summary>
    public LogLevel ConsoleMinLevel
    {
        get => _consoleFilter?.MinLevel ?? MinLevel;
        set
        {
            if (_consoleFilter is not null)
            {
                _consoleFilter.MinLevel = value;
            }
        }
    }

    /// <summary>会话文件 Appender（非 CQRS Trace 类别）的动态最低级别。</summary>
    public LogLevel FileMinLevel
    {
        get => _fileFilter?.MinLevel ?? MinLevel;
        set
        {
            if (_fileFilter is not null)
            {
                _fileFilter.MinLevel = value;
            }
        }
    }

    public string? SessionFilePath { get; }

    public ILogger CreateLogger(string name) => _factory.GetLogger(name, MinLevel);

    public void Flush()
    {
        foreach (var appender in _appenders)
        {
            appender.Flush();
        }
    }

    public void Dispose()
    {
        foreach (var appender in _appenders)
        {
            if (appender is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
