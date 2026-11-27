using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Abstractions.Input;
using Godot;

namespace Bladesmith2048.scripts.framework.input;

/// <summary>
///     Godot 输入事件窄转换器：在引擎输入事件与框架绑定描述符之间做有限形式的双向转换。
/// </summary>
/// <remarks>
///     <para>框架内部的 <c>GodotInputBindingCodec</c> 不可访问；本类只覆盖改键支持的四种输入形式
///     （按键按下非 Echo、鼠标按键、手柄按键、手柄轴），描述符统一经
///     <see cref="InputBindingDescriptorFactory" /> 生成，保证 Code 规范（InvariantCulture、
///     键/鼠标非零、轴方向 ±1）与该协议一致，原生用例做往返一致性验证。</para>
///     <para>支持的转换边界：带修饰组合不静默降级（由调用方先过滤）；轴方向来自输入符号，
///     捕获阈值为绝对值至少 0.5；具体引擎枚举的上限由引擎转换保证，不在纯策略层复制。</para>
///     <para>只在引擎进程内使用（构造 Godot 事件对象）；纯逻辑测试使用工厂字符串，不经本类。</para>
/// </remarks>
public static class GodotInputEventBindingAdapter
{
    /// <summary>轴绑定提交所需的最低绝对值（与工厂捕获阈值一致）。</summary>
    public const float AxisCaptureThreshold = 0.5f;

    /// <summary>把引擎输入事件转成绑定描述符；形式不支持或无效时返回 null。</summary>
    /// <remarks>按键仅接受按下且非 Echo，物理键码为零时回退键码；轴方向来自输入符号。</remarks>
    public static InputBindingDescriptor? TryCreateBinding(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEventKey key:
            {
                if (!key.Pressed || key.Echo)
                    return null;

                var keyCode = key.PhysicalKeycode != Key.None ? (int)key.PhysicalKeycode : (int)key.Keycode;
                if (keyCode == 0)
                    return null;

                return InputBindingDescriptorFactory.ForKey(keyCode);
            }

            case InputEventMouseButton mouse:
            {
                if (!mouse.Pressed)
                    return null;

                var buttonIndex = (int)mouse.ButtonIndex;
                if (buttonIndex == 0)
                    return null;

                return InputBindingDescriptorFactory.ForMouse(buttonIndex);
            }

            case InputEventJoypadButton joyButton:
            {
                var buttonIndex = (int)joyButton.ButtonIndex;
                if (buttonIndex < 0)
                    return null;

                return InputBindingDescriptorFactory.ForGamepadButton(buttonIndex);
            }

            case InputEventJoypadMotion motion:
            {
                var value = motion.AxisValue;
                if (!float.IsFinite(value) || MathF.Abs(value) < AxisCaptureThreshold)
                    return null;

                var axis = (int)motion.Axis;
                return InputBindingDescriptorFactory.ForGamepadAxis(axis, value);
            }

            default:
                return null;
        }
    }

    /// <summary>把绑定描述符转成引擎输入事件；描述符非法时抛出（调用方应在触及存储前完成校验）。</summary>
    /// <exception cref="ArgumentException">描述符为 null 或 Code 与框架协议不符。</exception>
    // 枚举转换的 0 值风险已在 ParseIndex 中显式拒绝（allowZero=false 的段不允许 0）
#pragma warning disable MA0099
    public static InputEvent CreateEvent(InputBindingDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        var parts = descriptor.Code.Split(':');
        switch (parts)
        {
            case ["key", var keyCodeText]:
                return new InputEventKey
                {
PhysicalKeycode = ParseKey(keyCodeText, descriptor),
                    Pressed = true,
                };

            case ["mouse", var buttonIndexText]:
                return new InputEventMouseButton
                {
ButtonIndex = ParseEnumIndex<MouseButton>(buttonIndexText, descriptor, allowZero: false),
                    Pressed = true,
                };

            case ["joy-button", var joyButtonIndexText]:
                // 改键按设备类别生效：手柄事件作用于全部手柄（Device = -1）
                return new InputEventJoypadButton
                {
ButtonIndex = ParseEnumIndex<JoyButton>(joyButtonIndexText, descriptor, allowZero: true),
                    Device = -1,
                };

            case ["joy-axis", var axisText, var directionText]:
                // 改键按设备类别生效：手柄事件作用于全部手柄（Device = -1）
                return new InputEventJoypadMotion
                {
Axis = ParseEnumIndex<JoyAxis>(axisText, descriptor, allowZero: true),
                    AxisValue = ParseDirection(directionText, descriptor),
                    Device = -1,
                };

            default:
                throw new ArgumentException(
                    $"Descriptor code '{descriptor.Code}' does not follow the binding protocol.",
                    nameof(descriptor));
        }
    }
#pragma warning restore MA0099

    private static Key ParseKey(string text, InputBindingDescriptor descriptor)
    {
        var index = ParseIndex(text, descriptor, allowZero: false);
        // 普通键可采用 Unicode；特殊键必须是引擎定义的枚举，不能接受掩码或随机大整数。
        if ((index >= 32 && index <= 0x10ffff && index is not (>= 0xd800 and <= 0xdfff))
            || (index > 0x400000 && Enum.IsDefined((Key)index)))
            return (Key)index;
        throw new ArgumentException("The key code is outside the supported engine range.", nameof(descriptor));
    }

    private static T ParseEnumIndex<T>(string text, InputBindingDescriptor descriptor, bool allowZero)
        where T : struct, Enum
    {
        var index = ParseIndex(text, descriptor, allowZero);
        var value = (T)Enum.ToObject(typeof(T), index);
        if (!Enum.IsDefined(value) || (typeof(T) == typeof(JoyButton) && index >= (int)JoyButton.Max)
            || (typeof(T) == typeof(JoyAxis) && index >= (int)JoyAxis.Max))
            throw new ArgumentException("The input index is outside the supported engine range.", nameof(descriptor));
        return value;
    }

    /// <summary>解析 InvariantCulture 十进制整数段。</summary>
    private static int ParseIndex(string text, InputBindingDescriptor descriptor, bool allowZero)
    {
        if (!int.TryParse(text, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var value)
            || (!allowZero && value == 0)
            || value < 0)
        {
            throw new ArgumentException(
                $"Descriptor code '{descriptor.Code}' has an invalid integer segment.",
                nameof(descriptor));
        }

        return value;
    }

    /// <summary>解析轴方向段（只允许 -1 或 1）。</summary>
    private static float ParseDirection(string text, InputBindingDescriptor descriptor)
    {
        if (text is not ("1" or "-1"))
            throw new ArgumentException(
                $"Descriptor code '{descriptor.Code}' has an invalid axis direction segment.",
                nameof(descriptor));

        return string.Equals(text, "1", StringComparison.Ordinal) ? 1f : -1f;
    }
}
