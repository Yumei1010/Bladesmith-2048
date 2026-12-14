using Bladesmith2048.scripts.framework.execution;

namespace Bladesmith2048.scripts.cqrs.setting.events;

/// <summary>
///     设置域顶层入口请求结果事件：统一覆盖 Applied / NoChange / Rejected / Canceled / Failed，
///     并显式汇报模型是否已写与引擎应用是否成功。
/// </summary>
public sealed class SettingsRequestResultEvent
{
    public required string RequestId { get; init; }

    public required string Operation { get; init; }

    public required OperationOutcome Outcome { get; init; }

    public string? Reason { get; init; }

    public bool ModelUpdated { get; init; }

    public bool EngineApplied { get; init; }
}
