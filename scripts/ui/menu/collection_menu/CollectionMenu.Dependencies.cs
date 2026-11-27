using Godot;

namespace Bladesmith2048.scripts.ui.menu.collection_menu;

public partial class CollectionMenu
{
    /// <summary>陈列格子容器（每格一件收集品）。</summary>
    /// <remarks>
    ///     不用 [GetNode]：本场景作为实例挂进主页面后，实例根的 owner 指向外层场景，
    ///     Godot 的 %unique 查询只查 owner 的注册表，房间自己的 unique 节点不可达（已实证）。
    ///     房间内部节点一律用相对路径注入（<c>GetNode&lt;T&gt;("名字")</c>）。
    /// </remarks>
    private GridContainer GridContainer = null!;
}
