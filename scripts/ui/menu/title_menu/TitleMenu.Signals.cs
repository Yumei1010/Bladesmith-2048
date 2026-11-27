using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.ui.menu.title_menu;

/// <remarks>
///     Godot 主线程禁止同步 CQRS 调用（框架 <c>GuardSyncCqrs</c>），命令统一走 <c>SendCommandDetached</c>。
///     菜单部件只抛语义事件，镜头漫游与房间切换由容器页（MainPage）统一驱动。
/// </remarks>
public partial class TitleMenu
{
    /// <summary>请求切到存档房间（MainPage 订阅后平移取景框）。</summary>
    public event Action? ContinueViewRequested;

    /// <summary>请求切到图鉴房间。</summary>
    public event Action? CollectionViewRequested;

    /// <summary>请求切到选项房间。</summary>
    public event Action? OptionViewRequested;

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
            _log.Error("打开棋盘失败", ex);
        }
    }

    [BindNodeSignal(nameof(ContinueButton), nameof(Button.Pressed))]
    private void OnContinueButtonPressed() => ContinueViewRequested?.Invoke();

    [BindNodeSignal(nameof(CollectionButton), nameof(Button.Pressed))]
    private void OnCollectionButtonPressed() => CollectionViewRequested?.Invoke();

    [BindNodeSignal(nameof(OptionButton), nameof(Button.Pressed))]
    private void OnOptionButtonPressed() => OptionViewRequested?.Invoke();

    [BindNodeSignal(nameof(QuitButton), nameof(Button.Pressed))]
    private void OnQuitButtonPressed() => GetTree().Quit();
}
