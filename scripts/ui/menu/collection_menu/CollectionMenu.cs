using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;

namespace Bladesmith2048.scripts.ui.menu.collection_menu;

/// <summary>
///     图鉴房间：以撒式大背景上的一个视图，格子里陈列收集品。
///     作为实例挂在主页面（MainPage）下，摄像机漫游到此处。
/// </summary>
/// <remarks>脚手架：交互与陈列逻辑待场景摆定后补。</remarks>
[Log]
[ContextAware]
public partial class CollectionMenu : Control
{
    /// <summary>节点就绪：节点注入 → 事件注册。</summary>
    public override void _Ready()
    {
        // 实例化边界上 %unique 不可达（见 Dependencies 注释），房间内节点用相对路径注入
        GridContainer = GetNode<GridContainer>("GridContainer");
        RegisterEvents();
    }
}
