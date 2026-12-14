using System;
using System.Threading.Tasks;
using GFramework.Core.SourceGenerators.Abstractions.Rule;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;
using Bladesmith2048.global;

namespace Bladesmith2048.scripts.ui.menu;

public partial class TemplatePage
{
    [GetSystem]
    private IUiRouter _uiRouter = null!;

    [GetNode]
    private Label TitleLabel = null!;

    [GetNode]
    private Button StartButton = null!;

    private async Task ReadyAsync(int session)
    {
        try
        {
            // 禁止使用 ConfigureAwait(false)，确保续体保留在 Godot 主线程
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _pageSessionId != session)
            {
                return;
            }

            _log.Debug("TemplatePage ready.");
        }
        catch (Exception ex)
        {
            _log.Error("TemplatePage initialization failed.", ex);
        }
    }
}
