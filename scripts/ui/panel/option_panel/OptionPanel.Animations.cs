using Bladesmith2048.scripts.cqrs.option_panel.command;
using Bladesmith2048.scripts.framework.command;
using Godot;

namespace Bladesmith2048.scripts.ui.panel.option_panel;

public partial class OptionPanel
{
    /// <summary>弹入时长。Elastic 的弹簧感随距离放大，长一点更稳。</summary>
    private const double EnterDuration = 0.8;

    /// <summary>收起时长（要短，避免阻塞玩家操作）。</summary>
    private const double ExitDuration = 0.15;

    /// <summary>按钮悬停单段回弹时长。</summary>
    private const double HoverPhaseDuration = 0.1;

    private static readonly NodePath _offsetTopPath = new("offset_top");
    private static readonly NodePath _offsetBottomPath = new("offset_bottom");
    private static readonly NodePath _offsetTransformScalePath = new("offset_transform_scale");

    /// <summary>从屏幕下方弹到场景中预设的居中位置。</summary>
    private void PlayEnter()
    {
        StopPanelTween();
        _isExiting = false;

        var targetTop = BackgroundPanel.OffsetTop;
        var height = BackgroundPanel.OffsetBottom - targetTop;

        BackgroundPanel.OffsetTop = GetViewportRect().Size.Y;
        BackgroundPanel.OffsetBottom = BackgroundPanel.OffsetTop + height;

        _panelTween = CreateTween().SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        _panelTween.TweenProperty(BackgroundPanel, _offsetTopPath, targetTop, EnterDuration);
        _panelTween.Parallel().TweenProperty(BackgroundPanel, _offsetBottomPath, targetTop + height, EnterDuration);
    }

    /// <summary>滑出屏幕底部后再由路由销毁本页面（幂等：退场中重复触发直接忽略）。</summary>
    private void PlayExit()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        var generation = ++_animationGeneration;
        StopPanelTween();

        var height = BackgroundPanel.OffsetBottom - BackgroundPanel.OffsetTop;
        var bottom = GetViewportRect().Size.Y;

        var tween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        _panelTween = tween;
        tween.TweenProperty(BackgroundPanel, _offsetTopPath, bottom, ExitDuration);
        tween.Parallel().TweenProperty(BackgroundPanel, _offsetBottomPath, bottom + height, ExitDuration);
        tween.Finished += () =>
        {
            if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _animationGeneration != generation)
            {
                return;
            }

            this.SendCommandDetached(new HideOptionPanelCommand(), _log);
        };
    }

    /// <summary>按钮悬停挤压回弹：同一按钮同一时刻只允许一个悬停补间控制缩放，先停旧再启新。</summary>
    private void PlayHover(Button button)
    {
        if (!IsVisibleInTree() || !GodotObject.IsInstanceValid(button))
        {
            return;
        }

        if (_hoverTweens.TryGetValue(button, out var previous) && previous.IsValid())
        {
            previous.Kill();
        }

        button.OffsetTransformScale = Vector2.One;
        var tween = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        _hoverTweens[button] = tween;
        tween.TweenProperty(button, _offsetTransformScalePath, new Vector2(0.8f, 1.2f), HoverPhaseDuration);
        tween.TweenProperty(button, _offsetTransformScalePath, Vector2.One, HoverPhaseDuration);
        tween.Finished += () =>
        {
            if (_hoverTweens.TryGetValue(button, out var current) && ReferenceEquals(current, tween))
            {
                _hoverTweens.Remove(button);
            }
        };
    }

    /// <summary>中止全部面板与按钮补间，并使在途退场回调失效、复位按钮缩放。</summary>
    private void StopAnimations()
    {
        _animationGeneration++;
        _isExiting = false;
        StopPanelTween();

        foreach (var (button, tween) in _hoverTweens)
        {
            if (tween.IsValid())
            {
                tween.Kill();
            }

            if (GodotObject.IsInstanceValid(button))
            {
                button.OffsetTransformScale = Vector2.One;
            }
        }

        _hoverTweens.Clear();
    }

    private void StopPanelTween()
    {
        if (_panelTween is not null && _panelTween.IsValid())
        {
            _panelTween.Kill();
        }

        _panelTween = null;
    }
}
