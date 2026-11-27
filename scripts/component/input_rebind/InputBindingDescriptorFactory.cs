using System.Globalization;
using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>
///     输入绑定描述工厂：把键码/按钮索引等原始信息转成框架绑定描述，并提供描述符校验与规范化。
/// </summary>
/// <remarks>
///     框架的 <c>GodotInputBindingCodec</c> 未公开，本类按相同的 Code 格式补齐：
///     <c>key:65</c> / <c>mouse:1</c> / <c>joy-button:0</c> / <c>joy-axis:0:-1</c>。
///     Code 是固定协议：始终使用 <see cref="CultureInfo.InvariantCulture" /> 格式化，
///     不随当前文化（例如负号被改写为 "~"）漂移。
///     只接受基本类型，可脱离 Godot 运行时单测；引擎枚举的上限校验由 Godot 适配层负责。
/// </remarks>
public static class InputBindingDescriptorFactory
{
    /// <summary>
    ///     创建键盘按键绑定。
    /// </summary>
    /// <param name="keyCode">物理键码；不允许为 0。</param>
    /// <param name="displayName">显示名（如 "W"）；为空时退化为键码文本。</param>
    /// <exception cref="ArgumentOutOfRangeException">键码为 0 时抛出。</exception>
    /// <returns>绑定描述。</returns>
    public static InputBindingDescriptor ForKey(int keyCode, string? displayName = null)
    {
        if (keyCode == 0)
            throw new ArgumentOutOfRangeException(nameof(keyCode), keyCode, "Key code cannot be zero");

        return new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            $"key:{keyCode.ToString(CultureInfo.InvariantCulture)}",
            displayName ?? $"Key {keyCode}");
    }

    /// <summary>
    ///     创建鼠标按键绑定。
    /// </summary>
    /// <param name="buttonIndex">鼠标按钮索引；不允许为 0。</param>
    /// <param name="displayName">显示名；为空时退化为按钮索引文本。</param>
    /// <exception cref="ArgumentOutOfRangeException">按钮索引为 0 时抛出。</exception>
    /// <returns>绑定描述。</returns>
    public static InputBindingDescriptor ForMouse(int buttonIndex, string? displayName = null)
    {
        if (buttonIndex == 0)
            throw new ArgumentOutOfRangeException(nameof(buttonIndex), buttonIndex, "Mouse button index cannot be zero");

        return new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.MouseButton,
            $"mouse:{buttonIndex.ToString(CultureInfo.InvariantCulture)}",
            displayName ?? $"Mouse {buttonIndex}");
    }

    /// <summary>
    ///     创建手柄按键绑定。
    /// </summary>
    /// <param name="buttonIndex">手柄按钮索引；允许 0，不接受负值。</param>
    /// <param name="displayName">显示名（如 "A"）；为空时退化为按钮索引文本。</param>
    /// <exception cref="ArgumentOutOfRangeException">按钮索引为负时抛出。</exception>
    /// <returns>绑定描述。</returns>
    public static InputBindingDescriptor ForGamepadButton(int buttonIndex, string? displayName = null)
    {
        if (buttonIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(buttonIndex), buttonIndex, "Gamepad button index cannot be negative");

        return new InputBindingDescriptor(
            InputDeviceKind.Gamepad,
            InputBindingKind.GamepadButton,
            $"joy-button:{buttonIndex.ToString(CultureInfo.InvariantCulture)}",
            displayName ?? $"Button {buttonIndex}");
    }

    /// <summary>
    ///     创建手柄轴绑定（按轴的当前值方向取 ±1）。
    /// </summary>
    /// <param name="axis">轴索引；允许 0，不接受负值。</param>
    /// <param name="value">轴的当前采样值；必须是有限数，符号决定方向。</param>
    /// <param name="displayName">显示名（如 "左摇杆 ←"）；为空时退化为轴索引文本。</param>
    /// <exception cref="ArgumentOutOfRangeException">轴索引为负时抛出。</exception>
    /// <exception cref="ArgumentException">采样值非有限数时抛出。</exception>
    /// <returns>绑定描述。</returns>
    public static InputBindingDescriptor ForGamepadAxis(int axis, float value, string? displayName = null)
    {
        if (axis < 0)
            throw new ArgumentOutOfRangeException(nameof(axis), axis, "Gamepad axis index cannot be negative");

        if (!float.IsFinite(value) || value == 0f)
            throw new ArgumentException("Axis sample must be a finite non-zero value", nameof(value));

        var direction = value > 0f ? 1f : -1f;
        return new InputBindingDescriptor(
            InputDeviceKind.Gamepad,
            InputBindingKind.GamepadAxis,
            $"joy-axis:{axis.ToString(CultureInfo.InvariantCulture)}:{direction.ToString(CultureInfo.InvariantCulture)}",
            displayName ?? $"Axis {axis}",
            direction);
    }

    /// <summary>
    ///     判断绑定是否属于指定设备类别（用于捕获时过滤其他设备的输入）。
    /// </summary>
    /// <returns>true 表示匹配。</returns>
    public static bool MatchesDevice(InputBindingDescriptor binding, InputDeviceKind deviceKind)
    {
        return binding.DeviceKind == deviceKind;
    }

    /// <summary>
    ///     校验并规范化一个绑定描述。
    /// </summary>
    /// <remarks>
    ///     校验内容：枚举已定义、设备与绑定种类匹配、Code 前缀与段数正确、
    ///     整数段为 InvariantCulture 十进制、键与鼠标按钮非零、轴索引非负且方向为 ±1、
    ///     轴绑定的 Code 方向与 <see cref="InputBindingDescriptor.AxisDirection" /> 一致、显示名非空。
    ///     校验失败返回 null；调用方以 <see cref="RebindOutcome.InvalidBinding" /> 处理。
    /// </remarks>
    /// <param name="binding">待校验的绑定。</param>
    /// <returns>规范化后的绑定；非法时返回 null。</returns>
    public static InputBindingDescriptor? Normalize(InputBindingDescriptor? binding)
    {
        if (binding is null)
            return null;

        if (!Enum.IsDefined(binding.DeviceKind) || !Enum.IsDefined(binding.BindingKind))
            return null;

        // 设备与种类必须匹配
        var isKeyboardMouse = binding.DeviceKind is InputDeviceKind.KeyboardMouse &&
                              binding.BindingKind is InputBindingKind.Key or InputBindingKind.MouseButton;
        var isGamepad = binding.DeviceKind is InputDeviceKind.Gamepad &&
                        binding.BindingKind is InputBindingKind.GamepadButton or InputBindingKind.GamepadAxis;
        if (!isKeyboardMouse && !isGamepad)
            return null;

        var code = binding.Code;
        if (string.IsNullOrWhiteSpace(code))
            return null;

        // Code 前缀、段数与数值段校验
        var parts = code.Split(':');
        if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
            return null;

        if (!TryValidateCode(binding, parts))
            return null;

        return binding;
    }

    /// <summary>
    ///     按 Code 前缀与段数校验数值段：整数段为 InvariantCulture 十进制、
    ///     键与鼠标按钮非零、轴索引非负且方向为 ±1、轴绑定的 Code 方向与
    ///     <see cref="InputBindingDescriptor.AxisDirection" /> 一致。
    /// </summary>
    /// <returns>true 表示 Code 与描述符完全匹配。</returns>
    private static bool TryValidateCode(InputBindingDescriptor binding, string[] parts)
    {
        switch (binding.BindingKind)
        {
            case InputBindingKind.Key when parts.Length == 2 && string.Equals(parts[0], "key", StringComparison.Ordinal):
                if (!TryParseNonZeroIndex(parts[1], out var keyCode) || keyCode == 0)
                    return false;

                break;

            case InputBindingKind.MouseButton when parts.Length == 2 && string.Equals(parts[0], "mouse", StringComparison.Ordinal):
                if (!TryParseNonZeroIndex(parts[1], out var button) || button == 0)
                    return false;

                break;

            case InputBindingKind.GamepadButton when parts.Length == 2 && string.Equals(parts[0], "joy-button", StringComparison.Ordinal):
                if (!TryParseNonZeroIndex(parts[1], out var gamepadButton) || gamepadButton < 0)
                    return false;

                break;

            case InputBindingKind.GamepadAxis when parts.Length == 3 && string.Equals(parts[0], "joy-axis", StringComparison.Ordinal):
                if (!TryParseNonZeroIndex(parts[1], out var axis) || axis < 0)
                    return false;

                // 方向段必须是 ±1 的 InvariantCulture 文本，且与 AxisDirection 一致
                if (!string.Equals(parts[2], "1", StringComparison.Ordinal) && !string.Equals(parts[2], "-1", StringComparison.Ordinal))
                    return false;

                var expected = string.Equals(parts[2], "1", StringComparison.Ordinal) ? 1f : -1f;
                if (binding.AxisDirection is not { } actual || !float.IsFinite(actual) || MathF.Abs(actual - expected) > 0f)
                    return false;

                break;

            default:
                return false;   // 段数/前缀与绑定种类不匹配
        }

        return true;
    }

    /// <summary>判断两个描述是否指向同一个实际绑定（设备、种类、规范 Code、轴方向）。</summary>
    public static bool Equivalent(InputBindingDescriptor left, InputBindingDescriptor right)
    {
        var leftNormalized = Normalize(left);
        var rightNormalized = Normalize(right);
        if (leftNormalized is null || rightNormalized is null)
            return false;

        return leftNormalized.DeviceKind == rightNormalized.DeviceKind &&
               leftNormalized.BindingKind == rightNormalized.BindingKind &&
               string.Equals(leftNormalized.Code, rightNormalized.Code, StringComparison.Ordinal) &&
               leftNormalized.AxisDirection.GetValueOrDefault().Equals(rightNormalized.AxisDirection.GetValueOrDefault());
    }

    /// <summary>InvariantCulture 十进制整数解析（禁止空白、符号之外的文本；负数允许用于错误判定）。</summary>
    private static bool TryParseNonZeroIndex(string text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
