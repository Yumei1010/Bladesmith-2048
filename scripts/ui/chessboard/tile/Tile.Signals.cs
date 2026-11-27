using GFramework.Godot.SourceGenerators.Abstractions;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    [BindNodeSignal(nameof(Self), nameof(ButtonDown))]
    private void OnTileButtonPressed() => OnTileClicked();

    [BindNodeSignal(nameof(Self), nameof(ButtonUp))]
    private void OnTileButtonUp() => OnTileReleased();

    [BindNodeSignal(nameof(Self), nameof(MouseEntered))]
    private void OnTileMouseEntered() => OnTileEntered();

    [BindNodeSignal(nameof(Self), nameof(MouseExited))]
    private void OnTileMouseExited() => OnTileExited();

    private void OnTileClicked()
    {
    }

    private void OnTileReleased()
    {
    }

    private void OnTileEntered() => PlayJelly();

    private void OnTileExited()
    {
    }
}
