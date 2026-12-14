using Godot;
using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.global;

namespace Bladesmith2048.scripts.ui.menu.title_menu;

public partial class TitleMenu
{
    [GetSystem] private ILocalizationManager _localization = null!;
    [GetSystem] private IUiRouter _uiRouter = null!;

    [GetNode] private Panel BackgroundPanel = null!;

    [GetNode] private Button StartButton = null!;
    [GetNode] private Button ContinueButton = null!;
    [GetNode] private Button CollectionButton = null!;
    [GetNode] private Button OptionButton = null!;
    [GetNode] private Button QuitButton = null!;

    private async Task ReadyAsync(int session)
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();

            // 交回主线程再碰节点（await 之后可能已在池线程）
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _pageSessionId != session)
            {
                return;
            }

            StartButton.Text = _localization.GetText("common", "title_menu.start");
            ContinueButton.Text = _localization.GetText("common", "title_menu.continue");
            CollectionButton.Text = _localization.GetText("common", "title_menu.collection");
            OptionButton.Text = _localization.GetText("common", "title_menu.option");
            QuitButton.Text = _localization.GetText("common", "title_menu.quit");
            _log.Debug("TitleMenu initialized.");
        }
        catch (Exception ex)
        {
            _log.Error("TitleMenu initialization failed.", ex);
        }
    }
}
