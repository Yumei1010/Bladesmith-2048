namespace Bladesmith2048.scripts.ui.page.main_page;

public partial class MainPage
{
    /// <summary>订阅页面关心的事件：菜单部件的语义事件 → 取景框平移到对应房间锚点。</summary>
    private void RegisterEvents()
    {
        TitleMenu.ContinueViewRequested += () => MoveCameraToView(SavedMenuNode);
        TitleMenu.CollectionViewRequested += () => MoveCameraToView(CollectionMenuNode);
        TitleMenu.OptionViewRequested += () => MoveCameraToView(OptionMenuNode);
    }
}
