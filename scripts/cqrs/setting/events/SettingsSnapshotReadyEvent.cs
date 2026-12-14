using Bladesmith2048.scripts.cqrs.setting.query.result;

namespace Bladesmith2048.scripts.cqrs.setting.events;

/// <summary>
///     设置快照就绪事件：响应首帧或重入快照请求，携带一致状态版本与请求标识。
/// </summary>
public sealed class SettingsSnapshotReadyEvent
{
    public required string RequestId { get; init; }

    public required long StateVersion { get; init; }

    public required SettingsView View { get; init; }
}
