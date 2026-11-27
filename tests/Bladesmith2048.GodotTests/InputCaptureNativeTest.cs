using Bladesmith2048.scripts.component.input_rebind;
using Bladesmith2048.scripts.framework.input;
using GFramework.Game.Abstractions.Input;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     改键捕获链路原生验收（I-10）：按键回显、释放、轴阈值、Keycode 回退与输入消费，
///     使用真实 GodotInputBindingStore 与 InputMap，不以工厂字符串测试代替。
/// </summary>
public sealed class InputCaptureNativeTest : INativeTest
{
    public string Name => "InputCapture.I10";

    public async Task RunAsync(NativeTestContext context)
    {
        var moveAction = new StringName("test_capture_move");
        var reservedAction = new StringName("test_capture_reserved");
        var deviceService = new InputDeviceService();

        // 默认 ui_ 动作占用大量常见按键：动态挑选空闲键，保证冲突场景可控
        var freeKeys = InputTestEnv.PickFreeKeys(deviceService, 3);
        InputMap.AddAction(moveAction);
        InputMap.ActionAddEvent(moveAction, new InputEventKey { PhysicalKeycode = freeKeys[0], Pressed = true });
        InputMap.AddAction(reservedAction);
        InputMap.ActionAddEvent(reservedAction, new InputEventKey { PhysicalKeycode = freeKeys[1], Pressed = true });

        try
        {
            var service = new InputRebindService(
                deviceService.BindingStore,
                new[] { "test_capture_move" },
                new GodotInputBindingCommitter());
            var adapter = new GodotInputCaptureAdapter(service);

            KeyboardCapture(context, service, adapter, moveAction, freeKeys);
            KeycodeFallback(context, service, adapter, freeKeys[2]);
            GamepadAxisCapture(context, service, adapter, moveAction, deviceService);
            DeviceMismatch(context, service, adapter, freeKeys[0]);
            ConflictRejection(context, service, adapter, moveAction, freeKeys[1], freeKeys[2]);
        }
        finally
        {
            InputMap.EraseAction(moveAction);
            InputMap.EraseAction(reservedAction);
        }

        await context.WaitFrames(1);
    }

    /// <summary>按键回显、释放与 Echo：消费规则与会话保持。</summary>
    private static void KeyboardCapture(
        NativeTestContext context, InputRebindService service,
        GodotInputCaptureAdapter adapter, StringName moveAction, List<Key> freeKeys)
    {
        // 按下空闲键 → 消费并落地，原键盘绑定消失
        service.BeginCapture("test_capture_move", InputDeviceKind.KeyboardMouse);
        var press = new InputEventKey { PhysicalKeycode = freeKeys[2], Pressed = true };
        var result = adapter.HandleInput(press);
        context.True(result.Consumed, "key press consumed");
        context.True(result.Result?.Outcome == RebindOutcome.Applied, "key press applied", result.Result?.Reason ?? "");
        var events = InputMap.ActionGetEvents(moveAction);
        context.Equal(1, events.Count, "keyboard group replaced");
        context.Equal(freeKeys[2], ((InputEventKey)events[0]).PhysicalKeycode, "physical keycode stored");
        context.False(service.IsCapturing, "capture ended after applied");

        // 释放事件：不提交、不消费、捕获保持
        service.BeginCapture("test_capture_move", InputDeviceKind.KeyboardMouse);
        var release = new InputEventKey { PhysicalKeycode = freeKeys[2], Pressed = false };
        result = adapter.HandleInput(release);
        context.False(result.Consumed, "key release not consumed");
        context.True(service.IsCapturing, "capture kept on release");

        // Echo 不提交、不消费
        var echo = new InputEventKey { PhysicalKeycode = freeKeys[2], Pressed = true, Echo = true };
        result = adapter.HandleInput(echo);
        context.False(result.Consumed, "echo not consumed");
        context.True(service.IsCapturing, "capture kept on echo");

        // 带修饰组合：不支持，不静默降级
        var combo = new InputEventKey { PhysicalKeycode = freeKeys[2], Pressed = true, CtrlPressed = true };
        result = adapter.HandleInput(combo);
        context.False(result.Consumed, "modifier combo not consumed");
        context.True(service.IsCapturing, "capture kept on modifier combo");
        service.CancelCapture();
    }

    /// <summary>Keycode 回退：PhysicalKeycode 为零时回退 Keycode。</summary>
    private static void KeycodeFallback(
        NativeTestContext context, InputRebindService service, GodotInputCaptureAdapter adapter, Key fallbackKey)
    {
        service.BeginCapture("test_capture_move", InputDeviceKind.KeyboardMouse);
        var fallback = new InputEventKey { Keycode = fallbackKey, Pressed = true };
        var result = adapter.HandleInput(fallback);
        context.True(result.Consumed, "keycode fallback consumed");
        context.Equal($"key:{(int)fallbackKey}", result.Binding?.Code, "keycode fallback code");
        service.CancelCapture();
    }

    /// <summary>轴阈值：低于 0.5 不提交不消费；高于阈值提交且键盘组保持。</summary>
    private static void GamepadAxisCapture(
        NativeTestContext context, InputRebindService service,
        GodotInputCaptureAdapter adapter, StringName moveAction, InputDeviceService deviceService)
    {
        // 默认 ui_ 动作占用常用摇杆轴：动态挑选空闲轴与方向
        var (axis, direction) = InputTestEnv.PickFreeAxis(deviceService);
        service.BeginCapture("test_capture_move", InputDeviceKind.Gamepad);
        var weak = new InputEventJoypadMotion { Axis = (JoyAxis)axis, AxisValue = direction * 0.3f };
        var result = adapter.HandleInput(weak);
        context.False(result.Consumed, "weak axis not consumed");
        context.True(service.IsCapturing, "capture kept on weak axis");

        var strong = new InputEventJoypadMotion { Axis = (JoyAxis)axis, AxisValue = direction * 0.8f };
        result = adapter.HandleInput(strong);
        context.True(result.Consumed, "strong axis consumed");
        var expectedCode = $"joy-axis:{axis}:{direction.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        context.Equal(expectedCode, result.Binding?.Code, "axis code");
        context.True(result.Result?.Outcome == RebindOutcome.Applied, "axis applied", result.Result?.Reason ?? "");
        var axisEvents = InputMap.ActionGetEvents(moveAction).OfType<InputEventJoypadMotion>().ToList();
        context.Equal(1, axisEvents.Count, "axis event added");
        context.Equal(MathF.Sign(direction), MathF.Sign(axisEvents[0].AxisValue), "axis direction sign");

        // 手柄组落地后，键盘组保持
        var keyboardAfter = InputMap.ActionGetEvents(moveAction).OfType<InputEventKey>().ToList();
        context.Equal(1, keyboardAfter.Count, "keyboard group kept after gamepad rebind");
    }

    /// <summary>设备不匹配：等手柄时敲键盘 → 不消费、捕获保持。</summary>
    private static void DeviceMismatch(
        NativeTestContext context, InputRebindService service, GodotInputCaptureAdapter adapter, Key key)
    {
        service.BeginCapture("test_capture_move", InputDeviceKind.Gamepad);
        var wrongDevice = new InputEventKey { PhysicalKeycode = key, Pressed = true };
        var result = adapter.HandleInput(wrongDevice);
        context.False(result.Consumed, "device mismatch not consumed");
        context.True(service.IsCapturing, "capture kept on device mismatch");
        service.CancelCapture();
    }

    /// <summary>冲突拒绝：保留动作占用 → 消费但状态不变，捕获保留可重试。</summary>
    private static void ConflictRejection(
        NativeTestContext context, InputRebindService service,
        GodotInputCaptureAdapter adapter, StringName moveAction, Key reservedKey, Key boundKey)
    {
        service.BeginCapture("test_capture_move", InputDeviceKind.KeyboardMouse);
        var conflict = new InputEventKey { PhysicalKeycode = reservedKey, Pressed = true };
        var result = adapter.HandleInput(conflict);
        context.True(result.Consumed, "conflict event consumed");
        context.Equal(RebindOutcome.RejectedConflict, result.Result?.Outcome, "conflict rejected");
        context.True(service.IsCapturing, "capture kept on conflict for retry");
        var eventsAfterConflict = InputMap.ActionGetEvents(moveAction).OfType<InputEventKey>().ToList();
        context.Equal(1, eventsAfterConflict.Count, "state unchanged on conflict");
        context.Equal(boundKey, eventsAfterConflict[0].PhysicalKeycode, "previous binding still bound");
        service.CancelCapture();
    }
}
