using System.Collections.Immutable;
using GFramework.Core.Abstractions.Utility;
using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;


/// <summary>
///     输入改键服务：捕获会话、描述符校验、按设备类别的冲突检测与定向提交。
/// </summary>
/// <remarks>
///     <para>纯策略门面：不读取 InputMap、不解析 <c>InputEvent</c>、不做文件 IO。
///     允许动作集合由构造显式传入并复制；动作发现放到 Godot 接线侧（见 <c>InputDeviceService</c>）。</para>
///     <para>改键粒度为"指定设备类别的绑定组替换"：键鼠属同一类别，手柄属另一类别；
///     一次改键把该动作该类别的绑定组替换为新绑定，其他类别保持原顺序。
///     冲突检测覆盖全部实际绑定（包括白名单外的动作）；保留动作与多重占用明确拒绝，
///     合法的单冲突同设备主绑定交换才执行交换。</para>
///     <para>存储读写通过 <see cref="IInputBindingCommitter" /> 定向提交，不用框架
///     <c>SetPrimaryBinding</c> 的全局交换（它可能跨设备、保留旧同类绑定并改掉白名单外动作）。</para>
/// </remarks>
public sealed class InputRebindService : IUtility
{
    private readonly IInputBindingStore _store;
    private readonly IInputBindingCommitter _committer;
    private readonly IInputSnapshotFileStore _fileStore;
    private readonly ImmutableArray<string> _rebindableActions;
    private string? _capturingAction;
    private InputDeviceKind _capturingDeviceKind = InputDeviceKind.Unknown;

    /// <summary>
    ///     构造改键服务。
    /// </summary>
    /// <param name="store">框架绑定存储（同一份权威输入状态）。</param>
    /// <param name="rebindableActions">参与改键的动作名集合；构造时复制，外部修改不影响服务。</param>
    /// <param name="committer">定向提交器；缺省使用把变更合并回完整快照的内存实现。</param>
    /// <exception cref="ArgumentNullException">store 或 rebindableActions 为 null 时抛出。</exception>
    public InputRebindService(
        IInputBindingStore store,
        IEnumerable<string> rebindableActions,
        IInputBindingCommitter? committer = null,
        IInputSnapshotFileStore? fileStore = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(rebindableActions);

        _store = store;
        _committer = committer ?? new SnapshotCommitter(store);
        _fileStore = fileStore ?? new GodotInputSnapshotFileStore();
        _rebindableActions = [.. rebindableActions.Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    ///     改键完成通知：参数为（动作名, 新绑定, 被交换的动作名或 null）。
    /// </summary>
    /// <remarks>
    ///     捕获状态与提交在内部完成后才更新与通知；订阅者异常被隔离，不会把成功改键报告为失败。
    /// </remarks>
    public event Action<string, InputBindingDescriptor, string?>? RebindCompleted;

    /// <summary>
    ///     捕获被取消的通知（主动取消或被新捕获替换）。
    /// </summary>
    public event Action? CaptureCancelled;

    /// <summary>
    ///     参与改键的动作名列表（构造时复制的只读快照）。
    /// </summary>
    public IReadOnlyList<string> RebindableActions => _rebindableActions;

    /// <summary>当前是否处于捕获状态。</summary>
    public bool IsCapturing => _capturingAction is not null;

    /// <summary>正在改键的动作名；未在捕获时为 null。</summary>
    public string? CapturingAction => _capturingAction;

    /// <summary>本次捕获限定的设备类别（键鼠或手柄）。</summary>
    public InputDeviceKind CapturingDeviceKind => _capturingDeviceKind;

    /// <summary>
    ///     进入捕获状态，等待玩家输入。
    /// </summary>
    /// <remarks>已有活动会话时先明确取消旧会话（发送 <see cref="CaptureCancelled" />），再开始新会话。</remarks>
    /// <exception cref="ArgumentException">动作不在允许集合、设备类别不支持改键时抛出（调用错误）。</exception>
    public void BeginCapture(string actionName, InputDeviceKind deviceKind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        if (!IsRebindable(actionName))
            throw new ArgumentException($"Action '{actionName}' is not rebindable.", nameof(actionName));

        if (deviceKind is not (InputDeviceKind.KeyboardMouse or InputDeviceKind.Gamepad))
            throw new ArgumentException($"Device kind '{deviceKind}' does not support rebinding.", nameof(deviceKind));

        if (_capturingAction is not null)
        {
            _capturingAction = null;
            _capturingDeviceKind = InputDeviceKind.Unknown;
            CaptureCancelled?.Invoke();
        }

        _capturingAction = actionName;
        _capturingDeviceKind = deviceKind;
    }

    /// <summary>
    ///     取消当前捕获；没有会话时无操作（幂等）。
    /// </summary>
    public void CancelCapture()
    {
        if (_capturingAction is null)
            return;

        _capturingAction = null;
        _capturingDeviceKind = InputDeviceKind.Unknown;
        CaptureCancelled?.Invoke();
    }

    /// <summary>
    ///     尝试用描述符完成当前捕获。
    /// </summary>
    /// <remarks>
    ///     设备不匹配或描述符非法时捕获保持不变（返回 <see cref="RebindOutcome.InvalidBinding" />）；
    ///     仅成功落地或无变化才结束捕获并发送完成通知。
    /// </remarks>
    /// <param name="binding">玩家输入对应的绑定描述。</param>
    public RebindResult TryCapture(InputBindingDescriptor binding)
    {
        if (_capturingAction is null)
            return RebindResult.InvalidBinding("No capture session is active");

        if (!InputBindingDescriptorFactory.MatchesDevice(binding, _capturingDeviceKind))
            return RebindResult.InvalidBinding($"Binding device {binding.DeviceKind} does not match the capturing device {_capturingDeviceKind}");

        var actionName = _capturingAction;
        var result = RebindCore(actionName, _capturingDeviceKind, binding);

        return result;
    }

    /// <summary>
    ///     不经捕获会话直接改键（例如从设置界面选择预设）。
    /// </summary>
    /// <exception cref="ArgumentException">动作不在允许集合时抛出（调用错误）。</exception>
    public RebindResult Rebind(string actionName, InputDeviceKind deviceKind, InputBindingDescriptor binding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        if (!IsRebindable(actionName))
            throw new ArgumentException($"Action '{actionName}' is not rebindable.", nameof(actionName));

        return RebindCore(actionName, deviceKind, binding);
    }

    /// <summary>
    ///     查找已实际占用该绑定的全部动作（包括不在允许集合内的动作）。
    /// </summary>
    /// <param name="binding">目标绑定。</param>
    /// <param name="excludeAction">排除的动作名（通常是发起改键的动作自身）。</param>
    /// <returns>全部冲突条目；无冲突时为空列表。</returns>
    public IReadOnlyList<BindingConflict> FindConflicts(InputBindingDescriptor binding, string? excludeAction = null)
    {
        return FindConflictsCore(binding, excludeAction);
    }

    /// <summary>
    ///     恢复单个受管理动作的默认绑定（默认值由框架存储负责，服务不保存第二份默认状态）。
    /// </summary>
    /// <exception cref="ArgumentException">动作不在允许集合时抛出。</exception>
    public RebindResult ResetAction(string actionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        if (!IsRebindable(actionName))
            throw new ArgumentException($"Action '{actionName}' is not rebindable.", nameof(actionName));

        try
        {
            _store.ResetAction(actionName);
        }
        catch (Exception error)
        {
            return RebindResult.StoreFailure($"Resetting action '{actionName}' failed: {error.Message}");
        }

        return RebindResult.Applied(
        [
            new InputBindingChange(actionName, InputDeviceKind.KeyboardMouse, GetBindings(actionName, InputDeviceKind.KeyboardMouse)),
            new InputBindingChange(actionName, InputDeviceKind.Gamepad, GetBindings(actionName, InputDeviceKind.Gamepad)),
        ]);
    }

    /// <summary>
    ///     逐一恢复全部受管理动作的默认绑定；不触碰白名单外的动作（例如引擎 ui_ 动作）。
    /// </summary>
    public RebindResult ResetManagedActions()
    {
        foreach (var action in _rebindableActions)
        {
            try
            {
                _store.ResetAction(action);
            }
            catch (Exception error)
            {
                return RebindResult.StoreFailure($"Resetting action '{action}' failed: {error.Message}");
            }
        }

        return RebindResult.Applied([]);
    }

    /// <summary>
    ///     导出框架描述符层的完整当前状态（不是原生 InputEvent 的无损序列化）。
    /// </summary>
    public InputBindingSnapshot ExportSnapshot()
    {
        return _store.ExportSnapshot();
    }

    /// <summary>
    ///     把受管理动作的完整绑定快照写入文件（Version=1）。
    /// </summary>
    /// <remarks>粒度有别于单次 Rebind：动作一旦出现，其键鼠与手柄组均由该列表恢复；未含的动作保持当前状态。</remarks>
    public InputSnapshotFileResult ExportOverrides(string resPath)
    {
        var managed = new HashSet<string>(_rebindableActions, StringComparer.Ordinal);
        var managedSnapshot = new InputBindingSnapshot(
            _store.ExportSnapshot().Actions
                .Where(action => managed.Contains(action.ActionName))
                .ToList());

        return _fileStore.Save(resPath, managedSnapshot);
    }

    /// <summary>
    ///     从文件读取覆盖并应用：通过定向提交边界恢复受管理动作，未包含的动作与保留动作不变。
    /// </summary>
    /// <remarks>空覆盖是无操作，不是清空 InputMap；加载失败不触发成功通知。</remarks>
    public InputSnapshotFileResult ApplyOverrides(string resPath)
    {
        var managed = new HashSet<string>(_rebindableActions, StringComparer.Ordinal);
        var loaded = _fileStore.Load(resPath, managed);
        if (loaded.Outcome is not InputSnapshotFileOutcome.Applied)
            return loaded;

        var snapshot = loaded.Snapshot!;
        var changes = new List<InputBindingChange>();
        foreach (var action in snapshot.Actions)
            foreach (var group in new[] { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad })
                changes.Add(new InputBindingChange(action.ActionName, group,
                    action.Bindings.Where(item => item.DeviceKind == group).ToList()));

        if (changes.Count == 0)
            return InputSnapshotFileResult.Applied();   // 空覆盖是无操作

        try
        {
            _committer.ApplyChanges(changes);
        }
        catch (Exception error)
        {
            return InputSnapshotFileResult.IoFailure($"Applying overrides failed: {error.Message}");
        }

        return InputSnapshotFileResult.Applied();
    }

    /// <summary>
    ///     读取指定动作在某类设备下的全部绑定。
    /// </summary>
    public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName, InputDeviceKind deviceKind)
    {
        return _store.GetBindings(actionName).Bindings
            .Where(binding => binding.DeviceKind == deviceKind)
            .ToList();
    }

    /// <summary>
    ///     读取指定动作在某类设备下的主绑定（第一个绑定，供显示）。
    /// </summary>
    public InputBindingDescriptor? GetPrimaryBinding(string actionName, InputDeviceKind deviceKind)
    {
        return GetBindings(actionName, deviceKind).FirstOrDefault();
    }

    /// <summary>动作是否在允许集合内。</summary>
    private bool IsRebindable(string actionName) =>
        _rebindableActions.Any(name => string.Equals(name, actionName, StringComparison.Ordinal));

    /// <summary>按设备组替换的核心流程（方案 §6.3 步骤 1-7；步骤内联以保证临时快照一致性）。</summary>
#pragma warning disable MA0051
    private RebindResult RebindCore(string actionName, InputDeviceKind deviceKind, InputBindingDescriptor binding)
    {
        if (deviceKind is not (InputDeviceKind.KeyboardMouse or InputDeviceKind.Gamepad))
            return RebindResult.InvalidBinding($"Device kind '{deviceKind}' does not support rebinding");

        // 1) 校验并规范化描述符
        var normalized = InputBindingDescriptorFactory.Normalize(binding);
        if (normalized is null)
            return RebindResult.InvalidBinding("The binding descriptor is invalid");

        var snapshot = _store.ExportSnapshot();
        var current = snapshot.Actions.FirstOrDefault(action =>
            string.Equals(action.ActionName, actionName, StringComparison.Ordinal));

        // 2) 本动作该设备组的当前绑定
        var group = current?.Bindings.Where(item => item.DeviceKind == deviceKind).ToList() ?? [];
        var oldPrimary = group.FirstOrDefault();

        // 3) 等价判定：组内恰好只有此绑定且无外部占用 → Unchanged
        var groupEquivalent = group.Count == 1 && InputBindingDescriptorFactory.Equivalent(group[0], normalized);
        var conflicts = FindConflictsCore(normalized, excludeAction: actionName);

        if (groupEquivalent && conflicts.Count == 0)
        {
            var unchangedChange = new InputBindingChange(actionName, deviceKind, [normalized]);
            NotifyRebindCompleted(actionName, normalized, swappedAction: null);
            return RebindResult.Unchanged([unchangedChange]);
        }

        // 4) 无冲突：只替换目标动作的该设备组
        if (conflicts.Count == 0)
            return Commit([new InputBindingChange(actionName, deviceKind, [normalized])], [actionName], null);

        // 5) 合法的单冲突同设备主绑定交换
        if (conflicts.Count == 1)
        {
            var conflict = conflicts[0];
            var swappable = IsRebindable(conflict.ActionName) &&
                            conflict.IsPrimary &&
                            oldPrimary is not null &&
                            !IsOccupiedByOther(snapshot, oldPrimary!, new HashSet<string>(StringComparer.Ordinal) { actionName, conflict.ActionName });

            if (swappable)
            {
                var swapKind = conflict.Binding.DeviceKind;
                return Commit(
                [
                    new InputBindingChange(actionName, deviceKind, [normalized]),
                    new InputBindingChange(conflict.ActionName, swapKind, [oldPrimary!]),
                ],
                [actionName, conflict.ActionName], conflict.ActionName);
            }
        }

        // 6) 保留动作、备用绑定、多重占用、旧主绑定被第三方占用 → 明确拒绝，状态不变
        var reason = conflicts.Count switch
        {
            1 => $"Binding is occupied by '{conflicts[0].ActionName}' and the conflict cannot be swapped automatically",
            _ => $"Binding is occupied by {conflicts.Count} actions and cannot be swapped automatically",
        };

        return RebindResult.RejectedConflict(reason);
    }
#pragma warning restore MA0051

    /// <summary>在完整快照中查找占用该绑定的全部动作（含白名单外）。</summary>
    private List<BindingConflict> FindConflictsCore(InputBindingDescriptor binding, string? excludeAction)
    {
        var conflicts = new List<BindingConflict>();
        var snapshot = _store.ExportSnapshot();

        foreach (var action in snapshot.Actions)
        {
            if (excludeAction is not null && string.Equals(action.ActionName, excludeAction, StringComparison.Ordinal))
                continue;

            // 该动作在冲突绑定的设备类别下的组；主绑定 = 组内第一个
            var group = action.Bindings.Where(item => item.DeviceKind == binding.DeviceKind).ToList();
            for (var index = 0; index < group.Count; index++)
            {
                if (InputBindingDescriptorFactory.Equivalent(group[index], binding))
                {
                    conflicts.Add(new BindingConflict(action.ActionName, group[index], IsPrimary: index == 0));
                    break;   // 同一动作同组只报告一次
                }
            }
        }

        return conflicts;
    }

    /// <summary>某绑定是否被排除名单之外的动作占用（用于交换前提校验）。</summary>
    private bool IsOccupiedByOther(
        InputBindingSnapshot snapshot,
        InputBindingDescriptor binding,
        IReadOnlySet<string> exclude)
    {
        foreach (var action in snapshot.Actions)
        {
            if (exclude.Contains(action.ActionName))
                continue;

            foreach (var existing in action.Bindings)
            {
                if (existing.DeviceKind == binding.DeviceKind &&
                    InputBindingDescriptorFactory.Equivalent(existing, binding))
                    return true;
            }
        }

        return false;
    }

    /// <summary>定向提交：先失败不提交；基础设施异常返回 StoreFailure 并保留状态不变的承诺被如实降级。</summary>
    private RebindResult Commit(
        IReadOnlyList<InputBindingChange> changes,
        IReadOnlyList<string> affected,
        string? swappedAction)
    {
        try
        {
            _committer.ApplyChanges(changes);
        }
        catch (Exception error)
        {
            return RebindResult.StoreFailure($"Committing rebinding failed: {error.Message}");
        }

        var affectedSnapshot = changes
            .Where(change => affected.Contains(change.ActionName, StringComparer.Ordinal))
            .ToList();

        var primary = changes[0];
        var binding = primary.Bindings.Count > 0 ? primary.Bindings[0] : null;

        if (binding is not null)
            NotifyRebindCompleted(primary.ActionName, binding, swappedAction);

        return RebindResult.Applied(affectedSnapshot);
    }

    /// <summary>改键完成通知：订阅者异常被隔离，不能破坏已提交的结果。</summary>
    private void NotifyRebindCompleted(string actionName, InputBindingDescriptor binding, string? swappedAction)
    {
        if (string.Equals(_capturingAction, actionName, StringComparison.Ordinal))
        {
            _capturingAction = null;
            _capturingDeviceKind = InputDeviceKind.Unknown;
        }
        var handlers = RebindCompleted;
        if (handlers is null)
            return;

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<string, InputBindingDescriptor, string?>)handler)(actionName, binding, swappedAction);
            }
            catch (Exception observerError)
            {
                System.Diagnostics.Trace.TraceError("InputRebindService: RebindCompleted observer threw: {0}", observerError);
            }
        }
    }

    /// <summary>内存提交器：把定向变更合并回完整快照后整体导入（供纯逻辑存储的测试与默认接线）。</summary>
    private sealed class SnapshotCommitter(IInputBindingStore store) : IInputBindingCommitter
    {
        public void ApplyChanges(IReadOnlyList<InputBindingChange> changes)
        {
            var snapshot = store.ExportSnapshot();
            var actions = snapshot.Actions.ToDictionary(
                static action => action.ActionName,
                static action => action.Bindings.ToList(),
                StringComparer.Ordinal);

            foreach (var change in changes)
            {
                if (!actions.TryGetValue(change.ActionName, out var bindings))
                {
                    bindings = [];
                    actions[change.ActionName] = bindings;
                }

                // 定向替换：移除该设备类别的现有组，再按目标列表追加
                bindings.RemoveAll(item => item.DeviceKind == change.DeviceKind);
                bindings.AddRange(change.Bindings);
            }

            store.ImportSnapshot(new InputBindingSnapshot(
                actions.Select(pair => new InputActionBinding(pair.Key, pair.Value)).ToList()));
        }
    }
}
