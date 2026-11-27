#pragma warning disable MA0048 // 文件内附带最小辅助类型
using Bladesmith2048.scripts.component.input_rebind;
using System.Globalization;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using Xunit.Abstractions;

namespace Bladesmith2048.Tests.research.components;

/// <summary>
///     改键组件回归（迁移自缺陷现状实验）：真实 <see cref="InputRebindService" /> +
///     真实框架 <see cref="InputBindingStore" /> + 真实 <see cref="InputBindingSnapshotCodec" />。
/// </summary>
/// <remarks>
///     只走纯 .NET 路径：不构造 Godot <c>InputEvent</c>，不读写真实 InputMap 或文件系统。
///     <c>GodotInputBindingStore</c> 的全局主绑定交换行为保留为框架能力探针（O-03）；
///     服务策略按本方案（按设备类别替换）另行回归。
///     原本这里记录的缺陷现状（null 结构抛异常、数字枚举被接受、白名单外交换、
///     文化负号写入 Code、白名单可被外部改写）已迁移为期望契约断言。
/// </remarks>
public sealed class InputBindingResearchTests(ITestOutputHelper output)
{
    /// <summary>C-1（I-06）：null 结构与数字枚举返回明确失败，不产出可应用快照。</summary>
    [Fact]
    public void 快照解析_坏结构_整体失败()
    {
        Assert.False(InputBindingSnapshotCodec.Deserialize("""{"Actions":{"jump":null}}""").Succeeded);
        Assert.False(InputBindingSnapshotCodec.Deserialize("""{"Actions":{"jump":[null]}}""").Succeeded);

        // 数字字符串枚举（未定义值）→ 明确失败
        const string numericEnumJson = """
            {"Actions":{"jump":[{"Device":"999","Kind":"Key","Code":"key:65","Name":"A"}]}}
            """;
        Assert.False(InputBindingSnapshotCodec.Deserialize(numericEnumJson).Succeeded);
    }

    /// <summary>C-1（I-07）：任何文化下 Code 始终为固定规范形式（负号不随文化漂移）。</summary>
    [Fact]
    public void 文化负号不影响Code规范()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        customCulture.NumberFormat.NegativeSign = "~";

        try
        {
            CultureInfo.CurrentCulture = customCulture;
            var binding = InputBindingDescriptorFactory.ForGamepadAxis(0, -1f);

            Assert.Equal("joy-axis:0:-1", binding.Code);   // 固定协议，不受文化影响
            Assert.Equal(-1f, binding.AxisDirection);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    /// <summary>I-03：白名单外动作的冲突完整报告，服务不静默交换保留动作。</summary>
    [Fact]
    public void 白名单外占用_被完整报告且服务拒绝静默交换()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
            new InputActionBinding("fire", [InputBindingDescriptorFactory.ForKey(74, "J")]),
            new InputActionBinding("inventory", [InputBindingDescriptorFactory.ForKey(73, "I")]),
        ]);
        var store = new InputBindingStore(defaults);

        // inventory 被排除在可改键白名单之外；冲突检测必须覆盖它
        var service = new InputRebindService(store, ["jump", "fire"]);
        var conflicts = service.FindConflicts(InputBindingDescriptorFactory.ForKey(73), "jump");

        var conflict = Assert.Single(conflicts);
        Assert.Equal("inventory", conflict.ActionName);

        // 服务层 Rebind：白名单外冲突不可交换 → 明确拒绝，状态不变
        var result = service.Rebind("jump", InputDeviceKind.KeyboardMouse, InputBindingDescriptorFactory.ForKey(73, "I"));

        Assert.Equal(RebindOutcome.RejectedConflict, result.Outcome);
        var after = store.ExportSnapshot();
        Assert.Equal(["key:32"], Codes(after, "jump"));
        Assert.Equal(["key:73"], Codes(after, "inventory"));   // inventory 未被改写
        Assert.Equal(["key:74"], Codes(after, "fire"));
    }

    /// <summary>I-02/I-04：手柄冲突时按设备交换——键鼠组不受影响，旧手柄主绑定互换。</summary>
    [Fact]
    public void 手柄冲突_按设备交换_键鼠组不变()
    {
        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("jump",
                [InputBindingDescriptorFactory.ForKey(32), InputBindingDescriptorFactory.ForGamepadButton(0)]),
            new InputActionBinding("fire",
                [InputBindingDescriptorFactory.ForKey(74), InputBindingDescriptorFactory.ForGamepadButton(1)]),
        ]));
        var service = new InputRebindService(store, ["jump", "fire"]);
        var conflicts = service.FindConflicts(InputBindingDescriptorFactory.ForGamepadButton(1), "jump");
        Assert.Equal("fire", Assert.Single(conflicts).ActionName);

        // 服务策略：手柄组单冲突主绑定交换
        var result = service.Rebind("jump", InputDeviceKind.Gamepad, InputBindingDescriptorFactory.ForGamepadButton(1));

        Assert.Equal(RebindOutcome.Applied, result.Outcome);
        var after = store.ExportSnapshot();
        Assert.Equal(["key:32", "joy-button:1"], Codes(after, "jump"));      // 键鼠组保留，手柄组替换
        Assert.Equal(["key:74", "joy-button:0"], Codes(after, "fire"));      // 手柄旧主绑定换给 fire
    }

    /// <summary>I-02：手柄改键保留键鼠组；旧的手柄组被整组替换（不再残留）。</summary>
    [Fact]
    public void 手柄改键_保留键鼠组()
    {
        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("jump",
                [InputBindingDescriptorFactory.ForKey(32), InputBindingDescriptorFactory.ForGamepadButton(0)]),
        ]));
        var service = new InputRebindService(store, ["jump"]);

        var result = service.Rebind("jump", InputDeviceKind.Gamepad, InputBindingDescriptorFactory.ForGamepadButton(2));

        Assert.Equal(RebindOutcome.Applied, result.Outcome);
        var after = store.ExportSnapshot();
        Assert.Equal(["key:32", "joy-button:2"], Codes(after, "jump"));      // 键鼠组原样保留
        Assert.Equal(2, after.Actions.Single(action => string.Equals(action.ActionName, "jump", StringComparison.Ordinal)).Bindings.Count);
    }

    /// <summary>O-03（框架能力探针）：保留记录——框架 <c>SetPrimaryBinding</c> 的全局交换语义与本项目策略不同，
    ///     服务已不再调用它；此测试锁定框架行为边界，防止上游变化被静默忽略。</summary>
    [Fact]
    public void 框架探针_全局主绑定交换的语义边界()
    {
        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding("jump",
                [InputBindingDescriptorFactory.ForKey(32), InputBindingDescriptorFactory.ForGamepadButton(0)]),
            new InputActionBinding("fire",
                [InputBindingDescriptorFactory.ForKey(74), InputBindingDescriptorFactory.ForGamepadButton(1)]),
        ]));

        // 直接调用框架 API（服务已不走此路径）：全局交换取整个动作列表的第一个绑定交换
        store.SetPrimaryBinding("jump", InputBindingDescriptorFactory.ForGamepadButton(1), swapIfTaken: true);

        var after = store.ExportSnapshot();
        output.WriteLine($"框架交换后 jump=[{string.Join(", ", Codes(after, "jump"))}]");
        output.WriteLine($"框架交换后 fire=[{string.Join(", ", Codes(after, "fire"))}]");

        // 固定观察：fire 的手柄绑定被替换成 jump 的键盘主绑定；jump 的旧手柄绑定仍保留
        // （这就是本项目改用定向提交的原因——此处仅锁定框架行为，不做策略断言。）
        Assert.Equal(new[] { "joy-button:1", "key:32", "joy-button:0" }, Codes(after, "jump"));
        Assert.Equal(new[] { "key:74", "key:32" }, Codes(after, "fire"));
    }

    /// <summary>I-01：允许名单被复制；借公开集合或修改输入集合都无法改变服务的允许范围。</summary>
    [Fact]
    public void 白名单_复制且不可被外部改写()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
            new InputActionBinding("inventory", [InputBindingDescriptorFactory.ForKey(73, "I")]),
        ]);

        var allowed = new List<string> { "jump" };
        var service = new InputRebindService(new InputBindingStore(defaults), allowed);

        // 公开视图是不可变数组（转型到可写 List 直接失败：值类型转换不是引用转换）
        Assert.IsNotType<List<string>>(service.RebindableActions);
        Assert.Throws<InvalidCastException>(() =>
            ((List<string>)service.RebindableActions).Add("inventory"));

        // 修改构造传入的集合：服务的允许范围不受影响
        allowed.Add("inventory");
        allowed.Remove("jump");

        Assert.Throws<ArgumentException>(
            () => service.BeginCapture("inventory", InputDeviceKind.KeyboardMouse));
        Assert.True(service.IsCapturing is false);
        service.BeginCapture("jump", InputDeviceKind.KeyboardMouse);
        Assert.True(service.IsCapturing);
        service.CancelCapture();
    }

    /// <summary>I-05：相同绑定返回 Unchanged；失败保持捕获；成功后通知恰好一次。</summary>
    [Fact]
    public void 捕获_等值返回Unchanged_成功通知恰好一次()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
            new InputActionBinding("fire", [InputBindingDescriptorFactory.ForKey(74, "J")]),
            new InputActionBinding("inventory", [InputBindingDescriptorFactory.ForKey(73, "I")]),
        ]);
        var store = new InputBindingStore(defaults);
        var service = new InputRebindService(store, ["jump", "fire"]);

        var completed = 0;
        service.RebindCompleted += (_, _, _) => completed++;

        service.BeginCapture("jump", InputDeviceKind.KeyboardMouse);

        // 相同绑定：无变化，捕获结束，通知一次
        var unchanged = service.TryCapture(InputBindingDescriptorFactory.ForKey(32, "Space"));
        Assert.Equal(RebindOutcome.Unchanged, unchanged.Outcome);
        Assert.False(service.IsCapturing);
        Assert.Equal(1, completed);

        // 可交换冲突：fire 占用 key:74（主绑定、fire 可改键）→ 自动交换，捕获结束
        service.BeginCapture("jump", InputDeviceKind.KeyboardMouse);
        var swapped = service.TryCapture(InputBindingDescriptorFactory.ForKey(74, "J"));
        Assert.Equal(RebindOutcome.Applied, swapped.Outcome);
        Assert.False(service.IsCapturing);
        Assert.Equal(2, completed);
        Assert.Equal(["key:32"], Codes(store.ExportSnapshot(), "fire"));   // fire 被换到 jump 的旧主绑定 key:32

        // 不可交换冲突：白名单外动作占用 → RejectedConflict，捕获保留
        service.BeginCapture("jump", InputDeviceKind.KeyboardMouse);
        var rejected = service.TryCapture(InputBindingDescriptorFactory.ForKey(73, "I"));
        Assert.Equal(RebindOutcome.RejectedConflict, rejected.Outcome);
        Assert.True(service.IsCapturing);
        Assert.Equal(2, completed);   // 拒绝不通知成功

        // 改成可用绑定：成功且通知恰好一次
        var applied = service.TryCapture(InputBindingDescriptorFactory.ForKey(76, "L"));
        Assert.Equal(RebindOutcome.Applied, applied.Outcome);
        Assert.False(service.IsCapturing);
        Assert.Equal(3, completed);
    }

    /// <summary>读取快照中指定动作的绑定 Code 列表（动作不存在时返回空列表）。</summary>
    private static List<string> Codes(InputBindingSnapshot snapshot, string actionName)
    {
        var action = snapshot.Actions.FirstOrDefault(candidate =>
            string.Equals(candidate.ActionName, actionName, StringComparison.Ordinal));
        if (action is null)
        {
            return new List<string>();
        }

        return action.Bindings.Select(binding => binding.Code).ToList();
    }
}
