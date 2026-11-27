using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>文件操作结果。</summary>
/// <param name="Outcome">结果种类。</param>
/// <param name="Snapshot">读取成功时的快照（Version=0 已投影到受管理动作）。</param>
/// <param name="Reason">失败原因（英文）；成功时为 null。</param>
public sealed record InputSnapshotFileResult(
    InputSnapshotFileOutcome Outcome,
    InputBindingSnapshot? Snapshot,
    string? Reason)
{
    /// <summary>写入成功。</summary>
    public static InputSnapshotFileResult Applied() => new(InputSnapshotFileOutcome.Applied, null, null);

    /// <summary>文件不存在。</summary>
    public static InputSnapshotFileResult NotFound() => new(InputSnapshotFileOutcome.NotFound, null, null);

    /// <summary>内容非法。</summary>
    public static InputSnapshotFileResult InvalidData(string reason) => new(InputSnapshotFileOutcome.InvalidData, null, reason);

    /// <summary>版本不支持。</summary>
    public static InputSnapshotFileResult UnsupportedVersion(string reason) => new(InputSnapshotFileOutcome.UnsupportedVersion, null, reason);

    /// <summary>IO 失败。</summary>
    public static InputSnapshotFileResult IoFailure(string reason) => new(InputSnapshotFileOutcome.IoFailure, null, reason);
}
