using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    private static readonly StringName _tileSizeParam = new("tile_size");
    private static readonly StringName _hatchSpacingParam = new("hatch_spacing");
    private static readonly StringName _hatchOpacityParam = new("hatch_opacity");
    private static readonly StringName _crossHatchParam = new("cross_hatch");
    private static readonly StringName _knockoutStrengthParam = new("knockout_strength");
    private static readonly StringName _knockoutHalfSizeParam = new("knockout_half_size");
    private static readonly StringName _innerFrameOpacityParam = new("inner_frame_opacity");
    private static readonly StringName _topBarOpacityParam = new("top_bar_opacity");
    private static readonly StringName _sweepStrengthParam = new("sweep_strength");
    private static readonly StringName _baseFillColorParam = new("base_fill_color");
    private static readonly StringName _hatchColorParam = new("hatch_color");

    private StyleBoxFlat? _normalStyleCache;
    private StyleBoxFlat? _hoverStyleCache;
    private StyleBoxFlat? _pressedStyleCache;
    private StyleBoxFlat? _disabledStyleCache;

    private readonly record struct TileBlueprintSpec(
        Color FillColor,
        Color BorderColor,
        int BorderWidth,
        Color TextColor,
        Color HatchColor,
        float HatchSpacing,
        float HatchOpacity,
        bool CrossHatch,
        float InnerFrameOpacity,
        float TopBarOpacity,
        float SweepStrength,
        string IndexCode);

    /// <summary>主题变更时移除本实例施加的旧 override 与副本缓存，并按新主题与当前数值重算，防递归重入。</summary>
    private void OnThemeChanged()
    {
        if (_isApplyingStyle)
        {
            return;
        }

        _isApplyingStyle = true;
        try
        {
            RemoveOwnedStyleOverride("normal", _normalStyleCache);
            RemoveOwnedStyleOverride("hover", _hoverStyleCache);
            RemoveOwnedStyleOverride("pressed", _pressedStyleCache);
            RemoveOwnedStyleOverride("disabled", _disabledStyleCache);
            ClearStyleCaches();
        }
        finally
        {
            _isApplyingStyle = false;
        }

        if (_currentValue > 0)
        {
            ApplyValueStyle(_currentValue);
        }
    }

    private void RemoveOwnedStyleOverride(string slot, StyleBoxFlat? ownedCache)
    {
        if (ownedCache is not null &&
            HasThemeStyleboxOverride(slot) &&
            ReferenceEquals(GetThemeStylebox(slot), ownedCache))
        {
            RemoveThemeStyleboxOverride(slot);
        }
    }

    private void ClearStyleCaches()
    {
        _normalStyleCache = null;
        _hoverStyleCache = null;
        _pressedStyleCache = null;
        _disabledStyleCache = null;
    }

    private void ApplyValueStyle(int value)
    {
        _isApplyingStyle = true;
        try
        {
            var spec = SpecFor(value);
            var fontSize = FontSizeFor(value);

            AddThemeFontSizeOverride("font_size", fontSize);
            AddThemeColorOverride("font_color", spec.TextColor);
            AddThemeColorOverride("font_focus_color", spec.TextColor);
            AddThemeColorOverride("font_pressed_color", spec.TextColor);
            AddThemeColorOverride("font_hover_color", spec.TextColor);
            AddThemeColorOverride("font_hover_pressed_color", spec.TextColor);
            AddThemeConstantOverride("outline_size", 0);

            ApplyStateStyleBoxes(spec);
            ApplySurfaceOverlay(value, spec);
            ApplyTierBadge(spec);
        }
        finally
        {
            _isApplyingStyle = false;
        }
    }

    private void ApplyStateStyleBoxes(TileBlueprintSpec spec)
    {
        _normalStyleCache ??= DuplicateStateStyle("normal");
        _hoverStyleCache ??= DuplicateStateStyle("hover");
        _pressedStyleCache ??= DuplicateStateStyle("pressed");
        _disabledStyleCache ??= DuplicateStateStyle("disabled");

        var cyan = Color.FromHtml("3cebff");

        if (_normalStyleCache is not null)
        {
            _normalStyleCache.BgColor = spec.FillColor;
            _normalStyleCache.BorderColor = spec.BorderColor;
            SetUniformBorder(_normalStyleCache, spec.BorderWidth);
            AddThemeStyleboxOverride("normal", _normalStyleCache);
        }

        if (_hoverStyleCache is not null)
        {
            _hoverStyleCache.BgColor = spec.FillColor.Luminance > 0.7f
                ? spec.FillColor
                : spec.FillColor.Lightened(0.08f);
            _hoverStyleCache.BorderColor = cyan;
            SetUniformBorder(_hoverStyleCache, Mathf.Max(spec.BorderWidth, 2));
            AddThemeStyleboxOverride("hover", _hoverStyleCache);
        }

        if (_pressedStyleCache is not null)
        {
            _pressedStyleCache.BgColor = spec.FillColor.Darkened(0.08f);
            _pressedStyleCache.BorderColor = cyan;
            SetUniformBorder(_pressedStyleCache, 3);
            AddThemeStyleboxOverride("pressed", _pressedStyleCache);
        }

        if (_disabledStyleCache is not null)
        {
            _disabledStyleCache.BgColor = Color.FromHtml("122f97");
            _disabledStyleCache.BorderColor = new Color(1f, 1f, 1f, 0.30f);
            SetUniformBorder(_disabledStyleCache, 1);
            AddThemeStyleboxOverride("disabled", _disabledStyleCache);
        }
    }

    private static void SetUniformBorder(StyleBoxFlat style, int width)
    {
        style.BorderWidthLeft = width;
        style.BorderWidthTop = width;
        style.BorderWidthRight = width;
        style.BorderWidthBottom = width;
    }

    private StyleBoxFlat? DuplicateStateStyle(string slot)
    {
        var source = GetThemeStylebox(slot) as StyleBoxFlat
            ?? GetThemeStylebox("normal") as StyleBoxFlat;
        return source?.Duplicate() as StyleBoxFlat;
    }

    private void ApplySurfaceOverlay(int value, TileBlueprintSpec spec)
    {
        if (GetNodeOrNull<ColorRect>("SurfaceOverlay")?.Material is not ShaderMaterial shaderMaterial)
            return;

        var knockoutHalf = value switch
        {
            >= 1000 => new Vector2(44f, 20f),
            >= 100 => new Vector2(36f, 22f),
            _ => new Vector2(26f, 22f)
        };

        shaderMaterial.SetShaderParameter(_tileSizeParam, Size.IsZeroApprox() ? CustomMinimumSize : Size);
        shaderMaterial.SetShaderParameter(_hatchSpacingParam, spec.HatchSpacing);
        shaderMaterial.SetShaderParameter(_hatchOpacityParam, spec.HatchOpacity);
        shaderMaterial.SetShaderParameter(_crossHatchParam, spec.CrossHatch ? 1.0f : 0.0f);
        shaderMaterial.SetShaderParameter(_knockoutStrengthParam, spec.HatchOpacity > 0.01f ? 1.0f : 0.0f);
        shaderMaterial.SetShaderParameter(_knockoutHalfSizeParam, knockoutHalf);
        shaderMaterial.SetShaderParameter(_innerFrameOpacityParam, spec.InnerFrameOpacity);
        shaderMaterial.SetShaderParameter(_topBarOpacityParam, spec.TopBarOpacity);
        shaderMaterial.SetShaderParameter(_sweepStrengthParam, spec.SweepStrength);
        shaderMaterial.SetShaderParameter(_baseFillColorParam, spec.FillColor);
        shaderMaterial.SetShaderParameter(_hatchColorParam, spec.HatchColor);
    }

    private void ApplyTierBadge(TileBlueprintSpec spec)
    {
        var badge = GetNodeOrNull<Label>("TierBadge");
        if (badge is null)
            return;

        badge.Text = spec.IndexCode;
        badge.AddThemeColorOverride("font_color", new Color(spec.TextColor.R, spec.TextColor.G, spec.TextColor.B, 0.78f));
    }

    private static int FontSizeFor(int value) => value switch
    {
        >= 10000 => 26,
        >= 1024 => 34,
        >= 128 => 42,
        _ => 50
    };

    /// <summary>克莱因蓝三色工程制图阶梯：纯白线框 → 白斜线剖面 → 电光青剖面 → 反白/电光青实心。</summary>
    private static TileBlueprintSpec SpecFor(int value)
    {
        var kleinBlue = Color.FromHtml("1941cb");
        var midBlue = Color.FromHtml("1538b5");
        var deepBlue = Color.FromHtml("112f9e");
        var abyssBlue = Color.FromHtml("0c2482");
        var pureWhite = Colors.White;
        var cyan = Color.FromHtml("3cebff");

        return value switch
        {
            2 => new(kleinBlue, pureWhite, 2, pureWhite, pureWhite, 12f, 0.0f, false, 0.0f, 0.0f, 0.0f, "01"),
            4 => new(kleinBlue, pureWhite, 2, pureWhite, pureWhite, 13f, 0.24f, false, 0.0f, 0.0f, 0.0f, "02"),
            8 => new(midBlue, pureWhite, 2, pureWhite, pureWhite, 9.5f, 0.36f, false, 0.0f, 0.0f, 0.0f, "03"),
            16 => new(midBlue, pureWhite, 2, pureWhite, pureWhite, 6.5f, 0.46f, false, 0.0f, 0.85f, 0.0f, "04"),
            32 => new(deepBlue, pureWhite, 2, pureWhite, pureWhite, 9.0f, 0.42f, true, 0.0f, 0.90f, 0.0f, "05"),
            64 => new(deepBlue, pureWhite, 3, pureWhite, pureWhite, 6.0f, 0.54f, false, 0.55f, 0.0f, 0.0f, "06"),
            128 => new(midBlue, cyan, 2, pureWhite, cyan, 9.0f, 0.46f, false, 0.0f, 0.0f, 0.25f, "07"),
            256 => new(deepBlue, cyan, 3, pureWhite, cyan, 6.5f, 0.56f, false, 0.0f, 0.0f, 0.45f, "08"),
            512 => new(abyssBlue, cyan, 3, cyan, cyan, 8.5f, 0.52f, true, 0.72f, 0.0f, 0.65f, "09"),
            1024 => new(pureWhite, pureWhite, 2, kleinBlue, kleinBlue, 10.0f, 0.16f, false, 0.0f, 0.0f, 0.35f, "10"),
            2048 => new(cyan, pureWhite, 2, abyssBlue, pureWhite, 9.0f, 0.26f, false, 0.0f, 0.0f, 0.80f, "11"),
            _ => new(pureWhite, cyan, 3, abyssBlue, cyan, 8.5f, 0.34f, true, 0.55f, 0.0f, 0.95f, "12")
        };
    }
}
