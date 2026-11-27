using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Abstractions.Input;
using Godot;

namespace Bladesmith2048.scripts.framework.input;

/// <summary>
///     Godot 捕获适配器：在引擎输入事件与改键纯策略之间做薄适配——
///     过滤不可捕获输入、转绑定描述符、决定是否消费事件。
/// </summary>
/// <remarks>
///     <para>接线顺序：输入事件先经 <see cref="InputDeviceService.Feed" /> 更新设备跟踪，再喂本适配器。</para>
///     <para>消费规则：仅「匹配当前捕获设备、且被用于一次提交尝试」的事件被消费
///     （冲突拒绝与提交失败同样消费，允许玩家重试）；无捕获会话、释放事件、按键 Echo、
///     带修饰组合、低于捕获阈值的轴、设备不匹配或无法识别的输入保持正常传播。</para>
///     <para>带修饰组合（Shift/Ctrl/Alt/Meta 按住时按键）本轮不支持改键：不静默降为无修饰按键，
///     保持捕获会话并让事件正常传播。</para>
///     <para>必须在引擎主线程调用（访问 InputMap 与 Godot 输入事件）。</para>
/// </remarks>
public sealed class GodotInputCaptureAdapter
{
    private readonly InputRebindService _service;

    /// <summary>创建捕获适配器。</summary>
    /// <param name="service">改键纯策略门面（捕获会话与按设备替换语义的唯一拥有者）。</param>
    /// <exception cref="ArgumentNullException">服务为 <see langword="null" />。</exception>
    public GodotInputCaptureAdapter(InputRebindService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        _service = service;
    }

    /// <summary>处理一个输入事件，返回是否消费与提交结果。</summary>
    /// <param name="inputEvent">引擎输入事件（主线程）。</param>
    /// <returns><see cref="GodotInputCaptureResult" />：Consumed 为 true 时携带描述符与服务结果。</returns>
    public GodotInputCaptureResult HandleInput(InputEvent inputEvent)
    {
        ArgumentNullException.ThrowIfNull(inputEvent);

        // 无捕获会话：事件保持正常传播
        if (!_service.IsCapturing)
            return GodotInputCaptureResult.Propagate();

        // 释放事件不提交（按键仅接受 Pressed）
        if (inputEvent is InputEventKey { Pressed: false })
            return GodotInputCaptureResult.Propagate();

        // 按键 Echo（长按重复）不提交
        if (inputEvent is InputEventKey { Echo: true })
            return GodotInputCaptureResult.Propagate();

        // 带修饰组合不支持：保持捕获会话，事件正常传播（不静默降级）
        if (inputEvent is InputEventKey key && HasModifierCombo(key))
            return GodotInputCaptureResult.Propagate();

        // 转描述符；无法识别的输入形式保持捕获并正常传播
        var binding = GodotInputEventBindingAdapter.TryCreateBinding(inputEvent);
        if (binding is null)
            return GodotInputCaptureResult.Propagate();

        // 设备不匹配：保持捕获，事件正常传播（例如等手柄时敲了键盘）
        if (!InputBindingDescriptorFactory.MatchesDevice(binding, _service.CapturingDeviceKind))
            return GodotInputCaptureResult.Propagate();

        // 提交尝试：无论结果（含冲突拒绝与提交失败）都消费该事件
        var result = _service.TryCapture(binding);
        return GodotInputCaptureResult.CommitAttempt(binding, result);
    }

    /// <summary>按键事件是否带修饰组合。</summary>
    private static bool HasModifierCombo(InputEventKey key)
    {
        return key.ShiftPressed || key.CtrlPressed || key.AltPressed || key.MetaPressed;
    }
}
