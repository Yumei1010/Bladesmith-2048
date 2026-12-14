using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    // 到达目标返回 true；替换、隐藏或退出导致中止时返回 false。
    public Task<bool> SlideToAsync(Vector2 target)
    {
        StopSlide();
        if (!IsInsideTree() || !IsVisibleInTree() || SlideDuration <= 0 || Position.IsEqualApprox(target))
        {
            Position = target;
            return Task.FromResult(true);
        }

        var completion = new TaskCompletionSource<bool>();
        _slideCompletion = completion;
        var tween = CreateTween();
        _slideTween = tween;
        tween.SetTrans(SlideTransition).SetEase(SlideEase);
        tween.TweenProperty(this, _positionPath, target, SlideDuration);
        tween.Finished += () =>
        {
            if (_slideTween != tween)
                return;

            _slideTween = null;
            _slideCompletion = null;
            Position = target;
            completion.TrySetResult(true);
        };
        return completion.Task;
    }

    private static readonly NodePath _positionPath = new("position");

    public void StopAllAnimations()
    {
        StopSlide();
        ResetHoverInteraction();
    }

    public void StopSlide()
    {
        var tween = _slideTween;
        var completion = _slideCompletion;
        _slideTween = null;
        _slideCompletion = null;
        if (tween is not null && tween.IsValid())
            tween.Kill();
        completion?.TrySetResult(false);
    }

    public void PlayJelly() => PlayHoverAnimation(horizontal: true);

    public void PlayGenerateAnimation()
    {
        if (!IsVisibleInTree())
            return;

        StopScaleAnimation();
        AnimationPlayer.Play("tile_generate");
        // 创建当帧就应用零缩放首帧，避免先闪出完整大小。
        AnimationPlayer.Advance(0);
    }

    private bool IsGenerating => AnimationPlayer.IsPlaying()
        && AnimationPlayer.CurrentAnimation == "tile_generate";

    private void PlayHoverAnimation(bool horizontal)
    {
        if (!IsVisibleInTree() || Disabled || IsGenerating)
            return;

        StopScaleAnimation();
        AnimationPlayer.Play(horizontal ? "tile_hover_h" : "tile_hover_v");
    }

    private void StopScaleAnimation()
    {
        if (IsInstanceValid(AnimationPlayer))
            AnimationPlayer.Stop();

        OffsetTransformScale = Vector2.One;
    }
}
