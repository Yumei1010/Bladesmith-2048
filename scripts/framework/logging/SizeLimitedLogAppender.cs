using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Logging;

namespace Bladesmith2048.scripts.framework.logging;

/// <summary>
///     单文件容量保护包装器：超出单文件字节上限后写入一条截断标记并停止追加，
///     防止长时间挂机或异常刷屏撑爆磁盘。
/// </summary>
public sealed class SizeLimitedLogAppender : ILogAppender, IDisposable
{
    public const long DefaultMaxFileBytes = 10L * 1024 * 1024;

    private readonly ILogAppender _inner;
    private readonly long _maxBytes;
    private readonly Lock _gate = new();
    private long _estimatedBytes;
    private bool _truncated;

    public SizeLimitedLogAppender(ILogAppender inner, long maxBytes = DefaultMaxFileBytes)
    {
        ArgumentNullException.ThrowIfNull(inner);
        if (maxBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBytes), maxBytes, "Max file size must be positive.");
        }

        _inner = inner;
        _maxBytes = maxBytes;
    }

    public bool IsTruncated
    {
        get
        {
            lock (_gate)
            {
                return _truncated;
            }
        }
    }

    public void Append(LogEntry entry)
    {
        lock (_gate)
        {
            if (_truncated)
            {
                return;
            }

            var entryBytes = EstimateBytes(entry);
            if (_estimatedBytes + entryBytes > _maxBytes)
            {
                _truncated = true;
                var notice = new LogEntry(
                    DateTime.UtcNow,
                    LogLevel.Warning,
                    nameof(SizeLimitedLogAppender),
                    $"Session log reached size cap ({_maxBytes} bytes). Further entries are suppressed.",
                    null,
                    null);
                _inner.Append(notice);
                _inner.Flush();
                return;
            }

            _estimatedBytes += entryBytes;
            _inner.Append(entry);
        }
    }

    public void Flush()
    {
        lock (_gate)
        {
            _inner.Flush();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_inner is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    private static long EstimateBytes(LogEntry entry)
    {
        // JSON 包装元数据 + 消息体 + 异常文本的保守估算
        long size = 96 + Encoding.UTF8.GetByteCount(entry.LoggerName) + Encoding.UTF8.GetByteCount(entry.Message);
        if (entry.Exception is not null)
        {
            size += Encoding.UTF8.GetByteCount(entry.Exception.ToString());
        }

        if (entry.Properties is not null)
        {
            foreach (var pair in entry.Properties)
            {
                size += Encoding.UTF8.GetByteCount(pair.Key) + 16;
                if (pair.Value is not null)
                {
                    size += Encoding.UTF8.GetByteCount(pair.Value.ToString() ?? string.Empty);
                }
            }
        }

        return size;
    }
}
