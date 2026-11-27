using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;

namespace Bladesmith2048.scripts.ui.menu.option_menu;

/// <summary>
///     选项房间：以撒式大背景上的一个视图，TabContainer 承载音频/画面/游戏/其他设置。
///     作为实例挂在主页面（MainPage）下，摄像机漫游到此处。
/// </summary>
/// <remarks>脚手架：设置控件接线待场景摆定后补（设置命令与查询已就绪）。</remarks>
[Log]
[ContextAware]
public partial class OptionMenu : Control
{
    /// <summary>节点就绪：节点注入 → 事件注册。</summary>
    public override void _Ready()
    {
        // 实例化边界上 %unique 不可达（见 Dependencies 注释），房间内节点用相对路径注入
        Tabs = GetNode<TabContainer>("TabContainer");
        RegisterEvents();
    }
}
