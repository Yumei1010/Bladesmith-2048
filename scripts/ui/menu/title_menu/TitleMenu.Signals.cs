using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.scripts.cqrs.main_page.command;
using Bladesmith2048.scripts.cqrs.main_page.command.input;
using Bladesmith2048.scripts.enums.ui;
using Bladesmith2048.scripts.framework.command;

namespace Bladesmith2048.scripts.ui.menu.title_menu;

/// <remarks>
///     Godot 主线程禁止同步 CQRS 调用（框架 <c>GuardSyncCqrs</c>），命令统一走 <c>SendCommandDetached</c>。
///     菜单部件通过展示导航命令请求切分区，镜头漫游由容器页（MainPage）订阅事件统一驱动。
/// </remarks>
public partial class TitleMenu
{
    /// <summary>开始游戏：把棋盘页面推入 Page 层。</summary>
    [BindNodeSignal(nameof(StartButton), nameof(Button.Pressed))]
    private void OnStartButtonPressed() => _ = PushChessboardAsync();

    private async Task PushChessboardAsync()
    {
        try
        {
            await _uiRouter.PushAsync(UiKey.Chessboard.ToString());
        }
        catch (Exception ex)
        {
            _log.Error("Failed to push chessboard page.", ex);
        }
    }

    [BindNodeSignal(nameof(ContinueButton), nameof(Button.Pressed))]
    private void OnContinueButtonPressed() => NavigateTo(MainPageSection.Saved);

    [BindNodeSignal(nameof(CollectionButton), nameof(Button.Pressed))]
    private void OnCollectionButtonPressed() => NavigateTo(MainPageSection.Collection);

    [BindNodeSignal(nameof(OptionButton), nameof(Button.Pressed))]
    private void OnOptionButtonPressed() => NavigateTo(MainPageSection.Option);

    [BindNodeSignal(nameof(QuitButton), nameof(Button.Pressed))]
    private void OnQuitButtonPressed() => GetTree().Quit();

    private void NavigateTo(MainPageSection section)
    {
        this.SendCommandDetached(
            new NavigateMainPageSectionCommand(new NavigateMainPageSectionCommandInput { Section = section }),
            _log);
    }
}
