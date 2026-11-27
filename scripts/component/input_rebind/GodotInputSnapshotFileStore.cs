using GFramework.Game.Abstractions.Input;
using Godot;
using File = System.IO.File;
using Directory = System.IO.Directory;
using Path = System.IO.Path;

namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>
///     Godot 侧快照文件仓储：路径解析（<c>user://</c>/<c>res://</c> → 真实路径）、文本 IO 与原子替换。
/// </summary>
/// <remarks>
///     <para>只在引擎进程内使用（路径解析依赖 Godot 原生库）；测试注入恒等解析器即可零 Godot 运行。</para>
///     <para>写入使用临时文件加替换，避免序列化错误覆盖旧文件。</para>
/// </remarks>
public sealed class GodotInputSnapshotFileStore(Func<string, string>? pathResolver = null) : IInputSnapshotFileStore
{
    private readonly Func<string, string> _resolvePath =
        pathResolver ?? (path => ProjectSettings.GlobalizePath(path));

    /// <inheritdoc />
    public InputSnapshotFileResult Save(string path, InputBindingSnapshot snapshot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(snapshot);

        string text;
        try
        {
            text = InputBindingSnapshotCodec.Serialize(snapshot);
        }
        catch (Exception error)
        {
            return InputSnapshotFileResult.InvalidData($"Serializing the snapshot failed: {error.Message}");
        }

        try
        {
            var absolutePath = _resolvePath(path);
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // 临时文件加替换：序列化/写入失败不覆盖旧文件
            var tempPath = absolutePath + ".tmp";
            File.WriteAllText(tempPath, text);

            if (File.Exists(absolutePath))
                File.Replace(tempPath, absolutePath, null);
            else
                File.Move(tempPath, absolutePath);

            return InputSnapshotFileResult.Applied();
        }
        catch (Exception error)
        {
            return InputSnapshotFileResult.IoFailure($"Writing the snapshot file failed: {error.Message}");
        }
    }

    /// <inheritdoc />
    public InputSnapshotFileResult Load(string path, IReadOnlySet<string>? managedActions)
    {
        if (string.IsNullOrWhiteSpace(path))
            return InputSnapshotFileResult.NotFound();

        string text;
        try
        {
            var absolutePath = _resolvePath(path);
            if (!File.Exists(absolutePath))
                return InputSnapshotFileResult.NotFound();

            text = File.ReadAllText(absolutePath);
        }
        catch (Exception error)
        {
            return InputSnapshotFileResult.IoFailure($"Reading the snapshot file failed: {error.Message}");
        }

        var parsed = InputBindingSnapshotCodec.Deserialize(text, managedActions);
        if (!parsed.Succeeded)
        {
            var isVersionIssue = parsed.Error?.Contains("version", StringComparison.OrdinalIgnoreCase) == true;
            return isVersionIssue
                ? InputSnapshotFileResult.UnsupportedVersion(parsed.Error!)
                : InputSnapshotFileResult.InvalidData(parsed.Error ?? "The snapshot document is invalid");
        }

        return new InputSnapshotFileResult(InputSnapshotFileOutcome.Applied, parsed.Snapshot, null);
    }
}
