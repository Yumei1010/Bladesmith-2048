using GFramework.Godot.SourceGenerators.Abstractions;

namespace Bladesmith2048.scripts.ui.chessboard.tile.ore;

public partial class Ore
{
    [BindNodeSignal(nameof(Self), nameof(ButtonDown))]
    private void OnOreButtonPressed() => OnOreClicked();

    [BindNodeSignal(nameof(Self), nameof(ButtonUp))]
    private void OnOreButtonUp() => OnOreReleased();

    [BindNodeSignal(nameof(Self), nameof(MouseEntered))]
    private void OnOreMouseEntered() => OnOreEntered();

    [BindNodeSignal(nameof(Self), nameof(MouseExited))]
    private void OnOreMouseExited() => OnOreExited();

    private void OnOreClicked()
    {
    }

    private void OnOreReleased()
    {
    }

    private void OnOreEntered()
    {
    }

    private void OnOreExited()
    {
    }
}
