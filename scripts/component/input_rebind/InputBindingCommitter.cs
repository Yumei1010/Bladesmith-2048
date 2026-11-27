using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;

// 结果类型、变更记录、提交接口与冲突条目同属一个契约，集中在一个文件。
#pragma warning disable MA0048

/// <summary>
///     改键结果：区分成功落地、无变化、冲突拒绝、绑定非法与存储提交失败。
/// </summary>
/// <remarks>
///     只有 <see cref="RebindOutcome.Applied" /> 与 <see cref="RebindOutcome.Unchanged" />
///     携带实际受影响动作的不可变快照；失败时不带任何变更。
/// </remarks>
public enum RebindOutcome
{
    /// <summary>改键已提交到存储。</summary>
    Applied,

    /// <summary>目标绑定与当前绑定等价，无需提交。</summary>
    Unchanged,

    /// <summary>存在不可自动处理的冲突（保留动作、备用绑定、多重占用等）。</summary>
    RejectedConflict,

    /// <summary>绑定描述非法或与当前会话不匹配。</summary>
    InvalidBinding,

    /// <summary>提交到存储时失败；实际状态可能已部分变化，需读取真实状态确认。</summary>
    StoreFailure
}

/// <summary>改键操作结果。</summary>
/// <param name="Outcome">结果种类。</param>
/// <param name="Reason">英文原因说明；成功时为 null。</param>
/// <param name="AffectedActions">实际受影响动作的变更快照；仅 Applied/Unchanged 提供。</param>
public sealed record RebindResult(
    RebindOutcome Outcome,
    string? Reason,
    IReadOnlyList<InputBindingChange>? AffectedActions)
{
    /// <summary>已提交。</summary>
    public static RebindResult Applied(IReadOnlyList<InputBindingChange> changes) =>
        new(RebindOutcome.Applied, null, changes);

    /// <summary>无变化（目标绑定与当前等价且无冲突）。</summary>
    public static RebindResult Unchanged(IReadOnlyList<InputBindingChange> changes) =>
        new(RebindOutcome.Unchanged, null, changes);

    /// <summary>冲突拒绝（状态不变，捕获会话保留）。</summary>
    public static RebindResult RejectedConflict(string reason) =>
        new(RebindOutcome.RejectedConflict, reason, null);

    /// <summary>绑定非法（状态不变）。</summary>
    public static RebindResult InvalidBinding(string reason) =>
        new(RebindOutcome.InvalidBinding, reason, null);

    /// <summary>存储提交失败（基础设施异常；实际状态可能已部分变化）。</summary>
    public static RebindResult StoreFailure(string reason) =>
        new(RebindOutcome.StoreFailure, reason, null);
}

/// <summary>一条定向变更：把某动作在指定设备类别下的绑定组整体替换为目标列表。</summary>
/// <param name="ActionName">动作名。</param>
/// <param name="DeviceKind">设备类别（键鼠或手柄）。</param>
/// <param name="Bindings">该设备类别的目标绑定列表（可为空 = 清空该组）。</param>
public sealed record InputBindingChange(
    string ActionName,
    InputDeviceKind DeviceKind,
    IReadOnlyList<InputBindingDescriptor> Bindings);

/// <summary>
///     窄提交接口：把校验完成的定向变更交给权威存储。
/// </summary>
/// <remarks>
///     与读取门面连接同一份输入状态，不另存第二份可写当前状态。
///     提交不保证跨动作事务：部分失败时调用方读取实际状态确认，不自动回滚。
/// </remarks>
public interface IInputBindingCommitter
{
    /// <summary>应用一批定向变更（动作 + 设备类别 + 目标绑定组）。</summary>
    /// <exception cref="Exception">基础设施失败时抛出，由调用方转为 <see cref="RebindOutcome.StoreFailure" />。</exception>
    void ApplyChanges(IReadOnlyList<InputBindingChange> changes);
}

/// <summary>
///     冲突条目：某个动作实际占用了目标绑定。
/// </summary>
/// <param name="ActionName">占用动作名（可以是白名单外的动作）。</param>
/// <param name="Binding">被占用的绑定（实际存储中的描述符）。</param>
/// <param name="IsPrimary">该绑定是否为占用动作在其设备类别下的主绑定。</param>
public sealed record BindingConflict(string ActionName, InputBindingDescriptor Binding, bool IsPrimary);

#pragma warning restore MA0048
