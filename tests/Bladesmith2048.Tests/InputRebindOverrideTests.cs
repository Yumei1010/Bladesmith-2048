using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace Bladesmith2048.Tests;

/// <summary>
///     覆盖导入与提交失败边界（方案批次 C 验收 I-06/I-08/I-09 的托管部分）。
/// </summary>
public class InputRebindOverrideTests
{
    /// <summary>注入失败的提交器：结果交付为 StoreFailure，报告状态可能已部分变化。</summary>
    private sealed class FailingCommitter : IInputBindingCommitter
    {
        public void ApplyChanges(IReadOnlyList<InputBindingChange> changes) =>
            throw new InvalidOperationException("commit failed");
    }

    [Fact]
    public void I08_覆盖导入_保留无关动作与保留动作()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
            new InputActionBinding("fire", [InputBindingDescriptorFactory.ForKey(74, "J")]),
            new InputActionBinding("inventory", [InputBindingDescriptorFactory.ForKey(73, "I")]),
        ]);
        var store = new InputBindingStore(defaults);
        var service = new InputRebindService(store, ["jump", "fire"], fileStore: CreateLocalFileStore());   // inventory 不受管理

        // 先改键，导出受管理动作快照
        _ = service.Rebind("jump", InputDeviceKind.KeyboardMouse, InputBindingDescriptorFactory.ForKey(76, "L"));
        Assert.Equal(["key:76"], service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));

        // store 回到默认（模拟重启）：inventory 未受管理且保持不变
        store.ImportSnapshot(defaults);
        var jumpKeyBefore = service.GetBindings("inventory", InputDeviceKind.KeyboardMouse).Select(static item => item.Code).ToList();

        // 手写覆盖文件：只含 jump（fire 未出现在文件中 → 保持当前状态）
        var overridePath = $"user://test-override-{Guid.NewGuid():N}.json";
        var snapshot = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(79, "O")]),
        ]);
        Assert.Equal(InputSnapshotFileOutcome.Applied, CreateLocalFileStore().Save(overridePath, snapshot).Outcome);

        var applied = service.ApplyOverrides(overridePath);
        Assert.Equal(InputSnapshotFileOutcome.Applied, applied.Outcome);

        // 覆盖恢复 jump；fire 不在文件中保持；inventory（保留动作）不变
        Assert.Equal(["key:79"], service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
        Assert.Equal(["key:74"], service.GetBindings("fire", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
        Assert.Equal(jumpKeyBefore, service.GetBindings("inventory", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
    }

    [Fact]
    public void I06_非法覆盖文件_不触发导入()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
        ]);
        var store = new InputBindingStore(defaults);
        var service = new InputRebindService(store, ["jump"], fileStore: CreateLocalFileStore());

        var badPath = $"user://test-bad-{Guid.NewGuid():N}.json";
        Assert.Equal(InputSnapshotFileOutcome.Applied, CreateLocalFileStore().Save(badPath, new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.Key, "key:65", "bad")]),
        ])).Outcome);   // 设备/种类不一致的坏条目

        var result = service.ApplyOverrides(badPath);

        Assert.Equal(InputSnapshotFileOutcome.InvalidData, result.Outcome);
        // 存储未被调用：jump 仍是默认
        Assert.Equal(["key:32"], service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
    }

    [Fact]
    public void I06_版本不支持_明确拒绝()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
        ]);
        var store = new InputBindingStore(defaults);
        var service = new InputRebindService(store, ["jump"], fileStore: CreateLocalFileStore());

        var path = $"user://test-version-{Guid.NewGuid():N}.json";
        const string json = """{"Version":99,"Actions":{"jump":[]}}""";

        // 恒等解析器下 user:// 前缀被去掉后写到测试工作目录（零 Godot）
        var plainPath = path.Replace("user://", string.Empty, StringComparison.Ordinal);
        File.WriteAllText(plainPath, json);

        var result = service.ApplyOverrides(path);

        Assert.Equal(InputSnapshotFileOutcome.UnsupportedVersion, result.Outcome);
        Assert.Equal(["key:32"], service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
    }

    [Fact]
    public void I09_提交失败交付StoreFailure_状态如实报告()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(32, "Space")]),
        ]);
        var store = new InputBindingStore(defaults);
        var service = new InputRebindService(store, ["jump"], new FailingCommitter());

        var result = service.Rebind("jump", InputDeviceKind.KeyboardMouse, InputBindingDescriptorFactory.ForKey(76, "L"));

        Assert.Equal(RebindOutcome.StoreFailure, result.Outcome);
        // 故障注入只验证异常边界：存储未被污染
        Assert.Equal(["key:32"], service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Select(static item => item.Code));
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 覆盖指定动作_缺失设备组必须清空(bool empty)
    {
        var store = new InputBindingStore(new InputBindingSnapshot([
            new InputActionBinding("jump", [InputBindingDescriptorFactory.ForKey(65), InputBindingDescriptorFactory.ForGamepadButton(0)]),
        ]));
        var fileStore = CreateLocalFileStore();
        var service = new InputRebindService(store, ["jump"], fileStore: fileStore);
        var path = Path.Combine(Path.GetTempPath(), $"override-review-{Guid.NewGuid():N}.json");
        try
        {
            fileStore.Save(path, new InputBindingSnapshot([
                new InputActionBinding("jump", empty ? [] : [InputBindingDescriptorFactory.ForKey(66)]),
            ]));
            Assert.Equal(InputSnapshotFileOutcome.Applied, service.ApplyOverrides(path).Outcome);
            Assert.Empty(service.GetBindings("jump", InputDeviceKind.Gamepad));
            Assert.Equal(empty ? 0 : 1, service.GetBindings("jump", InputDeviceKind.KeyboardMouse).Count);
        }
        finally { File.Delete(path); }
    }

    /// <summary>测试用文件仓储：恒等路径解析（去掉 user:// 前缀），写入当前工作目录，不触碰 Godot 原生库。</summary>
    private static GodotInputSnapshotFileStore CreateLocalFileStore() =>
        new(path => path.StartsWith("user://", StringComparison.Ordinal)
            ? path.Replace("user://", string.Empty, StringComparison.Ordinal)
            : path);
}
