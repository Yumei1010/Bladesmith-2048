namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>文件操作结果种类。</summary>
public enum InputSnapshotFileOutcome
{
    /// <summary>成功。</summary>
    Applied,

    /// <summary>文件不存在。</summary>
    NotFound,

    /// <summary>内容非法。</summary>
    InvalidData,

    /// <summary>版本不支持。</summary>
    UnsupportedVersion,

    /// <summary>IO 失败。</summary>
    IoFailure
}
