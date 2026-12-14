using Bladesmith2048.scripts.cqrs.setting.query.result;

namespace Bladesmith2048.scripts.cqrs.setting.events;

/// <summary>
///     设置变更事件：明确区分“模型目标值已更新（View）”与“引擎已成功应用（EngineApplied）”。
/// </summary>
public sealed class SettingsChangedEvent
{
    public required SettingsView View { get; init; }

    public required SettingsView PreviousView { get; init; }

    public required string Section { get; init; }

    public required bool EngineApplied { get; init; }

    public string? ApplyError { get; init; }

    public required string RequestId { get; init; }

    public long StateVersion => View.StateVersion;
}
