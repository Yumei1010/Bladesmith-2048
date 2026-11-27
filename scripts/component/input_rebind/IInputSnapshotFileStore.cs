using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>
///     快照文件仓储接口：注入式路径解析，让纯策略测试完全脱离 Godot 原生库。
/// </summary>
public interface IInputSnapshotFileStore
{
    /// <summary>把快照写入文件。</summary>
    /// <param name="path">仓储理解的路径（Godot 实现接受 <c>user://</c>/<c>res://</c>）。</param>
    /// <param name="snapshot">要写入的快照。</param>
    InputSnapshotFileResult Save(string path, InputBindingSnapshot snapshot);

    /// <summary>从文件读取并解析快照。</summary>
    /// <param name="path">仓储理解的路径。</param>
    /// <param name="managedActions">受管理动作集合；null 表示不按名单过滤。</param>
    InputSnapshotFileResult Load(string path, IReadOnlySet<string>? managedActions);
}
