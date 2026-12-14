using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    [Export(PropertyHint.Range, "0,1,0.01,or_greater")]
    public double SlideDuration { get; set; } = 0.14;

    [Export] public Tween.TransitionType SlideTransition { get; set; } = Tween.TransitionType.Cubic;

    [Export] public Tween.EaseType SlideEase { get; set; } = Tween.EaseType.Out;

    private int _currentValue;
    private bool _isApplyingStyle;
    private bool _awaitingHoverDirection;
    private Tween? _slideTween;
    private TaskCompletionSource<bool>? _slideCompletion;
}
