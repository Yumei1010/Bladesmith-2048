using Bladesmith2048.scripts.framework.input;
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;
using Godot;

namespace Bladesmith2048.GodotTests;

/// <summary>
///     原生输入用例的环境辅助：在真实 InputMap 的默认 ui_ 动作干扰下，动态挑选未被占用的键与轴。
/// </summary>
internal static class InputTestEnv
{
    /// <summary>从快照收集全部已占用绑定 Code，挑选 count 个空闲键码（ASCII 可打印区）。</summary>
    public static List<Key> PickFreeKeys(InputDeviceService deviceService, int count)
    {
        var occupied = CollectOccupiedCodes(deviceService);
        var free = new List<Key>();
        for (var code = 33; code <= 126 && free.Count < count; code++)
        {
            if (!Enum.IsDefined(typeof(Key), (long)code))
                continue;

            if (!occupied.Contains($"key:{code}"))
                free.Add((Key)code);
        }

        if (free.Count < count)
            throw new InvalidOperationException($"Not enough free key codes for {count} bindings.");

        return free;
    }

    /// <summary>从快照收集全部已占用绑定 Code，挑选一个空闲的（轴索引, 方向）。</summary>
    public static (int Axis, float Direction) PickFreeAxis(InputDeviceService deviceService)
    {
        var occupied = CollectOccupiedCodes(deviceService);
        for (var axis = 0; axis <= (int)JoyAxis.Max; axis++)
        {
            foreach (var direction in new[] { 1f, -1f })
            {
                if (!occupied.Contains($"joy-axis:{axis}:{direction.ToString(System.Globalization.CultureInfo.InvariantCulture)}"))
                    return (axis, direction);
            }
        }

        throw new InvalidOperationException("No free joy axis binding.");
    }

    /// <summary>全部动作（含默认 ui_ 动作）的已占用绑定 Code。</summary>
    private static HashSet<string> CollectOccupiedCodes(InputDeviceService deviceService)
    {
        var snapshot = deviceService.BindingStore.ExportSnapshot();
        return snapshot.Actions
            .SelectMany(action => action.Bindings)
            .Select(binding => binding.Code)
            .ToHashSet(StringComparer.Ordinal);
    }
}
