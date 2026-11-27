namespace Bladesmith2048.scripts.enums.ui;

/// <summary>
///     UI 页面键，与 <c>UiPageConfig</c>（场景配置）一一对应。
/// </summary>
public enum UiKey
{
    /// <summary>标题菜单（搬自 Template-Studio 的主菜单）。</summary>
    TitleMenu,

    /// <summary>设置弹窗（Overlay 层，搬自 Template-Studio）。</summary>
    OptionPanel,

    /// <summary>2048 棋盘页面。</summary>
    Chessboard,

    /// <summary>主页面（以撒式大背景容器页，计划作为启动页面）。</summary>
    MainPage,
}
