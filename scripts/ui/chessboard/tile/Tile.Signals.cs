using Godot;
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

    [BindNodeSignal(nameof(Self), nameof(VisibilityChanged))]
    private void OnTileVisibilityChanged()
    {
        if (!IsVisibleInTree())
        {
            StopSlide();
            ResetHoverInteraction();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (!_awaitingHoverDirection || Disabled || IsGenerating || @event is not InputEventMouseMotion motion)
            return;

        var delta = motion.Relative;
        if (delta.IsZeroApprox())
            return;

        _awaitingHoverDirection = false;
        PlayHoverAnimation(Mathf.Abs(delta.X) >= Mathf.Abs(delta.Y));
    }

    private void OnTileClicked()
    {
    }

    private void OnTileReleased()
    {
    }

    private void OnTileEntered()
    {
        _awaitingHoverDirection = true;
    }

    private void OnTileExited()
    {
        _awaitingHoverDirection = false;
    }

    private void ResetHoverInteraction()
    {
        _awaitingHoverDirection = false;
        StopScaleAnimation();
    }
}
