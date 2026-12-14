using System.IO;

namespace Bladesmith2048.scripts.framework.logging;

/// <summary>
///     会话日志文件辅助类：生成防撞名会话路径，并按保留数量与总目录容量清理历史会话日志。
/// </summary>
/// <remarks>
///     文件名格式：<c>yyyyMMdd_HHmmss_fff_&lt;pid&gt;.log</c>，既避免同秒多开冲突又保持字典序即时间序。
///     不依赖 Godot API，可独立单测。
/// </remarks>
public static class SessionLogFileHelper
{
    public const int DefaultKeepCount = 20;
    public const long DefaultMaxTotalBytes = 100L * 1024 * 1024;
    private const string LogFileExtension = ".log";

    public static SessionLogFileInfo Create(string logDirectoryPath, DateTime timestamp, int? processId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectoryPath);

        Directory.CreateDirectory(logDirectoryPath);

        var pid = processId ?? System.Environment.ProcessId;
        var fileName = $"{timestamp:yyyyMMdd_HHmmss_fff}_{pid}{LogFileExtension}";
        var fullPath = Path.Combine(logDirectoryPath, fileName);

        return new SessionLogFileInfo(fullPath, logDirectoryPath, fileName);
    }

    public static SessionLogFileInfo CreateNow(string logDirectoryPath) =>
        Create(logDirectoryPath, DateTime.Now);

    /// <summary>
    ///     清理历史会话日志：按文件名时间倒序保留最新 <paramref name="keepCount" /> 份，
    ///     且当目录总字节数超过 <paramref name="maxTotalBytes" /> 时继续从旧到新删至限额内。
    /// </summary>
    public static int PruneOldSessions(
        string logDirectoryPath,
        int keepCount = DefaultKeepCount,
        long maxTotalBytes = DefaultMaxTotalBytes)
    {
        if (string.IsNullOrWhiteSpace(logDirectoryPath) || !Directory.Exists(logDirectoryPath))
        {
            return 0;
        }

        var files = Directory
            .GetFiles(logDirectoryPath, "*" + LogFileExtension, SearchOption.TopDirectoryOnly)
            .OrderByDescending(static path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToArray();

        var keepLimit = Math.Max(0, keepCount);
        var keptBytes = 0L;
        var keptCount = 0;
        var deleted = 0;

        foreach (var file in files)
        {
            var fileSize = TryGetFileLength(file);
            var withinCount = keptCount < keepLimit;
            var withinBytes = maxTotalBytes <= 0 || keptBytes + fileSize <= maxTotalBytes;

            if (withinCount && withinBytes)
            {
                keptCount++;
                keptBytes += fileSize;
                continue;
            }

            if (TryDeleteFile(file))
            {
                deleted++;
            }
        }

        return deleted;
    }

    private static long TryGetFileLength(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
    }

    private static bool TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            // 文件被其他进程占用时跳过，不阻塞启动
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
