using Godot;
using GFramework.Core.SourceGenerators.Abstractions.Logging;
using GFramework.Core.SourceGenerators.Abstractions.Rule;

namespace Bladesmith2048.scripts.ui.chessboard.grid_cell;

/// <summary>
///     棋盘背景单格节点：外观由共享主题与场景 StyleBox 定义。
/// </summary>
[Log]
[ContextAware]
public partial class GridCell : Button
{
}
