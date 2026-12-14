using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace Bladesmith2048.scripts.ui.menu;

public partial class TemplatePage
{
    [BindNodeSignal(nameof(StartButton), nameof(Button.Pressed))]
    private void OnStartButtonPressed()
    {
        // this.SendCommandDetached(new StartGameCommand(), _log);
    }

    [BindNodeSignal(nameof(StartButton), nameof(Button.MouseEntered))]
    private void OnStartButtonMouseEntered()
    {
    }
}
