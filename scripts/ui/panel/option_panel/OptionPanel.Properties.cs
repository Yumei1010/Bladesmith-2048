using System.Collections.Generic;
using Godot;

namespace Bladesmith2048.scripts.ui.panel.option_panel;

/// <summary>
///     弹窗页面的本地展示状态与动画句柄。
/// </summary>
public partial class OptionPanel
{
    private int _pageSessionId;
    private int _animationGeneration;
    private bool _isExiting;

    /// <summary>弹入 / 收起共用的面板补间句柄。</summary>
    private Tween? _panelTween;

    /// <summary>每个按钮独占的悬停补间句柄，防止快速悬停并发改写同一缩放属性。</summary>
    private readonly Dictionary<Button, Tween> _hoverTweens = [];
}
