using Bladesmith2048.scripts.component.input_rebind;
using Bladesmith2048.scripts.framework.input;
using GFramework.Game.Abstractions.Input;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     定向提交保真原生验收（I-11）：提交后无关动作的修饰键、手柄设备细节、动作 deadzone，
///     以及本动作未编辑设备组的原始事件均保持（比较原始事件实例，不只比描述符 Code）。
/// </summary>
public sealed class InputCommitNativeTest : INativeTest
{
    public string Name => "InputCommit.I11";

    public async Task RunAsync(NativeTestContext context)
    {
        var actionA = new StringName("test_commit_a");
        var actionB = new StringName("test_commit_b");
        var deviceService = new InputDeviceService();
        // 默认 ui_ 动作占用常见按键：动态挑选空闲键作为改键目标
        var targetKey = InputTestEnv.PickFreeKeys(deviceService, 1)[0];
        SetupActions(actionA, actionB, out var aKeyboard, out var aGamepad, out var bChord);

        try
        {
            var service = new InputRebindService(
                deviceService.BindingStore,
                new[] { "test_commit_a" },
                new GodotInputBindingCommitter());

            KeyboardGroupReplacement(context, service, actionA, targetKey);
            UnrelatedPreservation(context, actionA, aGamepad, actionB, bChord);
            SnapshotRoundTrip(context, deviceService, targetKey);
            NewGamepadEvent(context, service, actionA);
        }
        finally
        {
            InputMap.EraseAction(actionA);
            InputMap.EraseAction(actionB);
        }

        await context.WaitFrames(1);
    }

    /// <summary>注册真实 InputMap 动作：A 含键盘+手柄组与自定义 deadzone，B 为带修饰和弦的无关动作。</summary>
    private static void SetupActions(
        StringName actionA, StringName actionB,
        out InputEventKey aKeyboard, out InputEventJoypadButton aGamepad, out InputEventKey bChord)
    {
        InputMap.AddAction(actionA);
        InputMap.ActionSetDeadzone(actionA, 0.7f);
        aKeyboard = new InputEventKey { PhysicalKeycode = Key.A, Pressed = true };
        aGamepad = new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = 2 };
        InputMap.ActionAddEvent(actionA, aKeyboard);
        InputMap.ActionAddEvent(actionA, aGamepad);

        InputMap.AddAction(actionB);
        bChord = new InputEventKey { PhysicalKeycode = Key.K, Pressed = true, CtrlPressed = true };
        InputMap.ActionAddEvent(actionB, bChord);
    }

    /// <summary>只替换 A 的键盘组为 W。</summary>
    private static void KeyboardGroupReplacement(
        NativeTestContext context, InputRebindService service, StringName actionA, Key targetKey)
    {
        var result = service.Rebind(
            "test_commit_a",
            InputDeviceKind.KeyboardMouse,
            InputBindingDescriptorFactory.ForKey((int)targetKey));
        context.True(result.Outcome == RebindOutcome.Applied, "rebind applied", result.Reason ?? "");

        var aEvents = InputMap.ActionGetEvents(actionA);
        var aKeyboardAfter = aEvents.OfType<InputEventKey>().ToList();
        context.Equal(1, aKeyboardAfter.Count, "keyboard group replaced");
        context.Equal(targetKey, aKeyboardAfter[0].PhysicalKeycode, "keyboard keycode replaced");
    }

    /// <summary>手柄组原始实例、deadzone 与无关动作的和弦事件（含修饰键）全部保持。</summary>
    private static void UnrelatedPreservation(
        NativeTestContext context, StringName actionA, InputEventJoypadButton aGamepad,
        StringName actionB, InputEventKey bChord)
    {
        var aEvents = InputMap.ActionGetEvents(actionA);
        var preservedGamepad = aEvents.OfType<InputEventJoypadButton>().Single();
        context.True(ReferenceEquals(aGamepad, preservedGamepad), "gamepad event instance preserved");
        context.Equal(2, preservedGamepad.Device, "gamepad device index kept");
        context.Equal(0.7f, InputMap.ActionGetDeadzone(actionA), "deadzone preserved");

        var bEvents = InputMap.ActionGetEvents(actionB);
        context.Equal(1, bEvents.Count, "unrelated action untouched");
        context.True(ReferenceEquals(bChord, bEvents[0]), "chord event instance preserved");
        context.True(((InputEventKey)bEvents[0]).CtrlPressed, "chord modifiers preserved");
    }

    /// <summary>快照往返一致：读回的 Code 与提交的描述符一致。</summary>
    private static void SnapshotRoundTrip(NativeTestContext context, InputDeviceService deviceService, Key targetKey)
    {
        var snapshot = deviceService.BindingStore.ExportSnapshot();
        var keyboardBindings = snapshot.Actions
            .Where(action => string.Equals(action.ActionName, "test_commit_a", StringComparison.Ordinal))
            .SelectMany(action => action.Bindings)
            .Where(binding => binding.DeviceKind == InputDeviceKind.KeyboardMouse)
            .ToList();
        context.Equal(1, keyboardBindings.Count, "snapshot keyboard group");
        context.Equal($"key:{(int)targetKey}", keyboardBindings[0].Code, "snapshot round-trip code");
    }

    /// <summary>新建手柄事件作用于全部设备（Device = -1）。</summary>
    private static void NewGamepadEvent(
        NativeTestContext context, InputRebindService service, StringName actionA)
    {
        var rebindGamepad = service.Rebind(
            "test_commit_a",
            InputDeviceKind.Gamepad,
            InputBindingDescriptorFactory.ForGamepadButton(5));
        context.True(rebindGamepad.Outcome == RebindOutcome.Applied, "gamepad rebind applied", rebindGamepad.Reason ?? "");
        var joyAfter = InputMap.ActionGetEvents(actionA).OfType<InputEventJoypadButton>().ToList();
        context.Equal(1, joyAfter.Count, "gamepad group replaced");
        context.Equal(-1, joyAfter[0].Device, "new gamepad event covers all devices");
    }
}
