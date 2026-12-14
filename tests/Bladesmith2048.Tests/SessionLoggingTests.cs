using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.logging;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Logging.Appenders;
using GFramework.Core.Logging.Formatters;

namespace Bladesmith2048.Tests;

/// <summary>
///     会话日志组件测试：防撞名命名、双端 Appender 动态过滤、容量上限与 JSON 落盘验证。
/// </summary>
public class SessionLoggingTests : IDisposable
{
    private readonly string _tempDir;

    public SessionLoggingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "gfw_template_logging_" + Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Create_固定时间戳与进程号_生成毫秒防撞名文件()
    {
        var timestamp = new DateTime(2026, 9, 7, 15, 30, 0, 123);

        var info = SessionLogFileHelper.Create(_tempDir, timestamp, processId: 4321);

        Assert.Equal("20260907_153000_123_4321.log", info.FileName);
        Assert.Equal(_tempDir, info.DirectoryPath);
        Assert.Equal(Path.Combine(_tempDir, "20260907_153000_123_4321.log"), info.FullPath);
    }

    [Fact]
    public void Create_同秒不同进程号_文件名不冲突()
    {
        var timestamp = new DateTime(2026, 9, 7, 15, 30, 0, 500);

        var first = SessionLogFileHelper.Create(_tempDir, timestamp, processId: 1001);
        var second = SessionLogFileHelper.Create(_tempDir, timestamp, processId: 1002);

        Assert.NotEqual(first.FileName, second.FileName);
    }

    [Fact]
    public void Create_自动创建目录()
    {
        var nested = Path.Combine(_tempDir, "nested", "logs");

        var info = SessionLogFileHelper.Create(nested, DateTime.Now);

        Assert.True(Directory.Exists(nested));
        Assert.False(File.Exists(info.FullPath), "仅创建目录，文件由 FileAppender 打开时创建");
    }

    [Fact]
    public void CreateNow_使用当前时间戳与当前进程号()
    {
        var before = DateTime.Now;
        var info = SessionLogFileHelper.CreateNow(_tempDir);
        var after = DateTime.Now;

        var stem = info.FileName[..^4];
        var lastUnderscore = stem.LastIndexOf('_');
        Assert.True(lastUnderscore > 0);

        var ts = DateTime.ParseExact(stem[..lastUnderscore], "yyyyMMdd_HHmmss_fff", null);
        var pid = int.Parse(stem[(lastUnderscore + 1)..]);

        Assert.Equal(Environment.ProcessId, pid);
        Assert.InRange(ts, before.AddSeconds(-1), after.AddSeconds(1));
    }

    [Fact]
    public void Provider_写入Json格式日志行()
    {
        var filePath = Path.Combine(_tempDir, "session_test.log");
        using (var provider = new SessionFileLoggerFactoryProvider(new FileAppender(filePath, new JsonLogFormatter())))
        {
            var logger = provider.CreateLogger("Test.Category");

            logger.Info("Hello {0}", "Framework");
            provider.Flush();
        }

        var lines = File.ReadAllLines(filePath);
        Assert.Single(lines);

        using var doc = System.Text.Json.JsonDocument.Parse(lines[0]);
        var root = doc.RootElement;
        Assert.Equal("INFO", root.GetProperty("level").GetString());
        Assert.Equal("Test.Category", root.GetProperty("logger").GetString());
        Assert.Equal("Hello Framework", root.GetProperty("message").GetString());
    }

    [Fact]
    public void Provider_结构化属性与异常写入Json()
    {
        var filePath = Path.Combine(_tempDir, "session_structured.log");
        using (var provider = new SessionFileLoggerFactoryProvider(new FileAppender(filePath, new JsonLogFormatter())))
        {
            var logger = (IStructuredLogger)provider.CreateLogger("Test.Structured");

            logger.Log(
                LogLevel.Error,
                "Operation failed.",
                new InvalidOperationException("boom"),
                ("scope", "inventory"));

            provider.Flush();
        }

        var json = File.ReadAllText(filePath);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("ERROR", root.GetProperty("level").GetString());
        Assert.Equal("inventory", root.GetProperty("properties").GetProperty("scope").GetString());
        var exception = root.GetProperty("exception");
        Assert.Contains("InvalidOperationException", exception.GetProperty("type").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void PruneOldSessions_按数量保留最新文件()
    {
        Directory.CreateDirectory(_tempDir);
        var names = new[]
        {
            "20260101_010101_000_1.log", "20260202_020202_000_1.log", "20260303_030303_000_1.log",
            "20260404_040404_000_1.log", "20260505_050505_000_1.log"
        };
        foreach (var name in names)
        {
            File.WriteAllText(Path.Combine(_tempDir, name), "{}");
        }

        var deleted = SessionLogFileHelper.PruneOldSessions(_tempDir, keepCount: 2);

        Assert.Equal(3, deleted);
        var remaining = Directory.GetFiles(_tempDir, "*.log").Select(Path.GetFileName)
            .OrderBy(static n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "20260404_040404_000_1.log", "20260505_050505_000_1.log" }, remaining);
    }

    [Fact]
    public void PruneOldSessions_超总目录字节上限时从旧到新清理()
    {
        Directory.CreateDirectory(_tempDir);
        var payload = new string('x', 1024);
        var names = new[]
        {
            "20260101_000001_000_1.log",
            "20260101_000002_000_1.log",
            "20260101_000003_000_1.log"
        };
        foreach (var name in names)
        {
            File.WriteAllText(Path.Combine(_tempDir, name), payload);
        }

        // 数量允许留 10 份，但总容量只允许留 2500 字节 → 最多保留最新 2 份
        var deleted = SessionLogFileHelper.PruneOldSessions(_tempDir, keepCount: 10, maxTotalBytes: 2500);

        Assert.Equal(1, deleted);
        var remaining = Directory.GetFiles(_tempDir, "*.log").Select(Path.GetFileName)
            .OrderBy(static n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "20260101_000002_000_1.log", "20260101_000003_000_1.log" }, remaining);
    }

    [Fact]
    public void PruneOldSessions_目录不存在时返回0()
    {
        var deleted = SessionLogFileHelper.PruneOldSessions(Path.Combine(_tempDir, "not-exist"), keepCount: 5);
        Assert.Equal(0, deleted);
    }

    [Fact]
    public void FilteringLogAppender_独立过滤并动态响已缓存日志器调级()
    {
        var consoleEntries = new List<LogEntry>();
        var fileEntries = new List<LogEntry>();

        var consoleFilter = new FilteringLogAppender(new MemoryAppender(consoleEntries), LogLevel.Info);
        var fileFilter = new FilteringLogAppender(
            new MemoryAppender(fileEntries),
            LogLevel.Info,
            ExecutionTraceScope.TraceLoggerCategory);

        using var provider = new SessionFileLoggerFactoryProvider(consoleFilter, fileFilter)
        {
            MinLevel = LogLevel.Trace
        };

        var appLogger = provider.CreateLogger("App.Game");
        var traceLogger = provider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory);

        // Release 默认：控制台屏蔽 Debug/Trace，文件常开 Cqrs.Trace
        appLogger.Debug("debug-1");
        traceLogger.Trace("trace-1");
        appLogger.Info("info-1");

        Assert.Single(consoleEntries);
        Assert.Equal("info-1", consoleEntries[0].Message);

        Assert.Equal(2, fileEntries.Count);
        Assert.Equal("trace-1", fileEntries[0].Message);
        Assert.Equal("info-1", fileEntries[1].Message);

        // 动态调级：已缓存的 appLogger 无需重新创建即生效
        consoleFilter.MinLevel = LogLevel.Debug;
        appLogger.Debug("debug-2");

        Assert.Equal(2, consoleEntries.Count);
        Assert.Equal("debug-2", consoleEntries[1].Message);
    }

    [Fact]
    public void SizeLimitedLogAppender_超出单文件上限写截断提示并停止追加()
    {
        var entries = new List<LogEntry>();
        using var limited = new SizeLimitedLogAppender(new MemoryAppender(entries), maxBytes: 400);

        for (var i = 0; i < 10; i++)
        {
            limited.Append(new LogEntry(DateTime.UtcNow, LogLevel.Info, "Test", new string('a', 80), null, null));
        }

        Assert.True(limited.IsTruncated);
        Assert.True(entries.Count < 10);
        Assert.Contains("size cap", entries[^1].Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class MemoryAppender(List<LogEntry> sink) : ILogAppender
    {
        public void Append(LogEntry entry) => sink.Add(entry);

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}
