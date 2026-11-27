using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Abstractions.Input;
using Godot;

namespace Bladesmith2048.scripts.framework.input;

/// <summary>
///     Godot 定向提交器：把校验完成的定向变更应用到真实 InputMap，
///     只替换受影响动作的受影响设备组，保留其他一切原始 InputEvent 与动作元数据。
/// </summary>
/// <remarks>
///     <para>与读取门面连接同一 InputMap，不另存第二份可写当前状态；不使用全量 Import 快照
///     （全量导入会按描述符重建全部事件，可能改变无关动作的修饰键与设备细节）。</para>
///     <para>清除前完成全部目标事件转换（不支持的原生输入形式在转换阶段明确拒绝，不悄悄降级）；
///     分类现有事件时无法识别的原始事件保守保留（不清除，避免丢失未知形式）。</para>
///     <para>提交不保证跨动作事务：部分失败时抛出异常由服务层转为 <see cref="RebindOutcome.StoreFailure" />，
///     上层读取实际状态确认，不自动回滚。必须在引擎主线程调用。</para>
/// </remarks>
public sealed class GodotInputBindingCommitter : IInputBindingCommitter
{
    /// <summary>应用一批定向变更（动作 + 设备类别 + 目标绑定组）。</summary>
    /// <exception cref="InvalidOperationException">变更条目非法。</exception>
    /// <exception cref="InvalidOperationException">目标描述符无法转换为原生事件（不修改任何状态）。</exception>
    public void ApplyChanges(IReadOnlyList<InputBindingChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (changes.Count == 0)
            return;

        // 预校验阶段：先完成全部目标事件转换，任一失败都不触及 InputMap
        var planned = new List<(InputBindingChange Change, List<InputEvent> Events)>(changes.Count);
        foreach (var change in changes)
        {
            ValidateChange(change);

            var events = new List<InputEvent>(change.Bindings.Count);
            foreach (var descriptor in change.Bindings)
            {
                InputEvent nativeEvent;
                try
                {
                    nativeEvent = GodotInputEventBindingAdapter.CreateEvent(descriptor);
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException(
                        $"Descriptor '{descriptor.Code}' for action '{change.ActionName}' cannot be converted to a native input event: {error.Message}",
                        error);
                }

                if (nativeEvent is null)
                    throw new InvalidOperationException(
                        $"Descriptor '{descriptor.Code}' for action '{change.ActionName}' cannot be converted to a native input event.");

                events.Add(nativeEvent);
            }

            planned.Add((change, events));
        }

        // 应用阶段：逐条定向替换
        foreach (var (change, events) in planned)
            ApplySingle(change, events);
    }

    /// <summary>替换一个动作在指定设备类别下的绑定组；其他设备组与其他动作完全不动。</summary>
    private static void ApplySingle(InputBindingChange change, List<InputEvent> newEvents)
    {
        var action = new StringName(change.ActionName);
        if (!InputMap.HasAction(action))
            throw new InvalidOperationException($"Action '{change.ActionName}' does not exist in the InputMap.");

        // 分类现有事件：属于目标设备组的清除，其他组（含无法识别的形式）保守保留
        foreach (var existingEvent in InputMap.ActionGetEvents(action))
        {
            var descriptor = GodotInputEventBindingAdapter.TryCreateBinding(existingEvent);
            var belongsToGroup = descriptor is not null && descriptor.DeviceKind == change.DeviceKind;

            if (belongsToGroup)
                InputMap.ActionEraseEvent(action, existingEvent);
        }

        // 追加目标事件（不改 deadzone 等动作元数据）
        foreach (var newEvent in newEvents)
            InputMap.ActionAddEvent(action, newEvent);
    }

    /// <summary>校验单条变更的参数。</summary>
    private static void ValidateChange(InputBindingChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        if (string.IsNullOrWhiteSpace(change.ActionName))
            throw new InvalidOperationException("Change has an empty action name.");

        if (change.DeviceKind is not (InputDeviceKind.KeyboardMouse or InputDeviceKind.Gamepad))
            throw new InvalidOperationException(
                $"Change for action '{change.ActionName}' has unsupported device kind '{change.DeviceKind}'.");

        if (change.Bindings is null)
            throw new ArgumentNullException(nameof(change), "Bindings of the change must not be null.");
    }
}
