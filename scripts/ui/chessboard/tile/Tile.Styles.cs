using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    private static readonly StringName TileSizeParam = new("tile_size");
    private static readonly StringName ShimmerStrengthParam = new("shimmer_strength");
    private static readonly StringName GlowStrengthParam = new("glow_strength");
    private static readonly StringName GlowColorParam = new("glow_color");

    private StyleBoxFlat? _normalStyleCache;
    private StyleBoxFlat? _hoverStyleCache;
    private StyleBoxFlat? _pressedStyleCache;
    private StyleBoxFlat? _disabledStyleCache;

    private readonly record struct TileVisualSpec(
        Color BaseColor,
        Color LipColor,
        Color TextColor,
        Color GlowColor,
        float ShimmerStrength,
        float GlowStrength);

    private void ApplyValueStyle(int value)
    {
        var spec = VisualSpecFor(value);
        var fontSize = FontSizeFor(value);

        AddThemeFontSizeOverride("font_size", fontSize);
        AddThemeColorOverride("font_color", spec.TextColor);
        AddThemeColorOverride("font_focus_color", spec.TextColor);
        AddThemeColorOverride("font_pressed_color", spec.TextColor);
        AddThemeColorOverride("font_hover_color", spec.TextColor);
        AddThemeColorOverride("font_hover_pressed_color", spec.TextColor);
        AddThemeConstantOverride("outline_size", 0);

        ApplyStateStyleBoxes(spec);
        ApplySurfaceOverlay(spec);
    }

    private void ApplyStateStyleBoxes(TileVisualSpec spec)
    {
        _normalStyleCache ??= DuplicateStateStyle("normal");
        _hoverStyleCache ??= DuplicateStateStyle("hover");
        _pressedStyleCache ??= DuplicateStateStyle("pressed");
        _disabledStyleCache ??= DuplicateStateStyle("disabled");

        if (_normalStyleCache is not null)
        {
            _normalStyleCache.BgColor = spec.BaseColor;
            _normalStyleCache.BorderColor = spec.LipColor;
            AddThemeStyleboxOverride("normal", _normalStyleCache);
        }

        if (_hoverStyleCache is not null)
        {
            _hoverStyleCache.BgColor = spec.BaseColor.Lightened(0.06f);
            _hoverStyleCache.BorderColor = spec.LipColor.Lightened(0.06f);
            AddThemeStyleboxOverride("hover", _hoverStyleCache);
        }

        if (_pressedStyleCache is not null)
        {
            _pressedStyleCache.BgColor = spec.BaseColor.Darkened(0.05f);
            _pressedStyleCache.BorderColor = spec.LipColor.Darkened(0.05f);
            AddThemeStyleboxOverride("pressed", _pressedStyleCache);
        }

        if (_disabledStyleCache is not null)
        {
            _disabledStyleCache.BgColor = spec.BaseColor.Lerp(Color.FromHtml("d9d2c7"), 0.55f);
            _disabledStyleCache.BorderColor = spec.LipColor.Lerp(Color.FromHtml("c8bfb2"), 0.55f);
            AddThemeStyleboxOverride("disabled", _disabledStyleCache);
        }
    }

    private StyleBoxFlat? DuplicateStateStyle(string slot)
    {
        var source = GetThemeStylebox(slot) as StyleBoxFlat
            ?? GetThemeStylebox("normal") as StyleBoxFlat;
        return source?.Duplicate() as StyleBoxFlat;
    }

    private void ApplySurfaceOverlay(TileVisualSpec spec)
    {
        if (GetNodeOrNull<ColorRect>("SurfaceOverlay")?.Material is not ShaderMaterial shaderMaterial)
            return;

        shaderMaterial.SetShaderParameter(TileSizeParam, Size.IsZeroApprox() ? CustomMinimumSize : Size);
        shaderMaterial.SetShaderParameter(ShimmerStrengthParam, spec.ShimmerStrength);
        shaderMaterial.SetShaderParameter(GlowStrengthParam, spec.GlowStrength);
        shaderMaterial.SetShaderParameter(GlowColorParam, spec.GlowColor);
    }

    private static int FontSizeFor(int value) => value switch
    {
        >= 10000 => 24,
        >= 128 => 36,
        _ => 48
    };

    /// <summary>柔和莫兰迪陶釉色谱：低饱和温润过渡，久看不累眼且等级清晰可辨。</summary>
    private static TileVisualSpec VisualSpecFor(int value)
    {
        var darkInk = Color.FromHtml("474139");
        var goldInk = Color.FromHtml("423724");
        var warmWhite = Color.FromHtml("fffdf9");

        return value switch
        {
            2 => new(
                Color.FromHtml("efe9df"), Color.FromHtml("d9d0c1"),
                darkInk, Color.FromHtml("ffffff"), 0.0f, 0.0f),
            4 => new(
                Color.FromHtml("e7dac5"), Color.FromHtml("cfc0a7"),
                darkInk, Color.FromHtml("ffffff"), 0.0f, 0.0f),
            8 => new(
                Color.FromHtml("e8b288"), Color.FromHtml("cf966b"),
                warmWhite, Color.FromHtml("fff1e0"), 0.0f, 0.0f),
            16 => new(
                Color.FromHtml("e39272"), Color.FromHtml("c97758"),
                warmWhite, Color.FromHtml("ffe8db"), 0.0f, 0.0f),
            32 => new(
                Color.FromHtml("da766a"), Color.FromHtml("bf5d52"),
                warmWhite, Color.FromHtml("ffe0dc"), 0.15f, 0.0f),
            64 => new(
                Color.FromHtml("cd6477"), Color.FromHtml("b04c5f"),
                warmWhite, Color.FromHtml("ffdce3"), 0.25f, 0.0f),
            128 => new(
                Color.FromHtml("e8c46b"), Color.FromHtml("cca64e"),
                goldInk, Color.FromHtml("fff6d4"), 0.42f, 0.12f),
            256 => new(
                Color.FromHtml("eab454"), Color.FromHtml("cf983a"),
                goldInk, Color.FromHtml("fff2c6"), 0.56f, 0.22f),
            512 => new(
                Color.FromHtml("f1ca52"), Color.FromHtml("d4ac37"),
                goldInk, Color.FromHtml("fff8cf"), 0.70f, 0.34f),
            1024 => new(
                Color.FromHtml("6ab8a5"), Color.FromHtml("519c8a"),
                warmWhite, Color.FromHtml("dffcf4"), 0.84f, 0.58f),
            2048 => new(
                Color.FromHtml("5ba8c8"), Color.FromHtml("428dab"),
                warmWhite, Color.FromHtml("dcf7ff"), 0.96f, 0.80f),
            _ => new(
                Color.FromHtml("9b83c7"), Color.FromHtml("7e67ab"),
                warmWhite, Color.FromHtml("efe6ff"), 1.0f, 0.92f)
        };
    }
}
