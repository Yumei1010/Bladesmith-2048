using System.Globalization;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    private static readonly StringName _panelSizeParam = new("panel_size");

    private static readonly Color _kleinBlueColor = Color.FromHtml("1941cb");
    private static readonly Color _electricCyanColor = Color.FromHtml("3cebff");
    private static readonly Color _pureWhiteColor = Colors.White;

    private StyleBoxFlat? _segmentActiveStyle;
    private StyleBoxFlat? _segmentIdleStyle;
    private StyleBoxFlat? _segmentHoverStyle;
    private string _activeProfileId = "classic4_endless";

    private void SyncBlueprintBackground()
    {
        if (GetNodeOrNull<Panel>("%BackgroundPanel") is not { Material: ShaderMaterial shaderMaterial } background)
            return;

        var panelSize = background.Size.IsZeroApprox() ? Size : background.Size;
        if (!panelSize.IsZeroApprox())
            shaderMaterial.SetShaderParameter(_panelSizeParam, panelSize);
    }

    private void BindBlueprintToolbar()
    {
        if (GetNodeOrNull<Button>("%ProfileBtn1") is { } btn1)
            btn1.Pressed += OnProfile1Pressed;
        if (GetNodeOrNull<Button>("%ProfileBtn2") is { } btn2)
            btn2.Pressed += OnProfile2Pressed;
        if (GetNodeOrNull<Button>("%ProfileBtn3") is { } btn3)
            btn3.Pressed += OnProfile3Pressed;
        if (GetNodeOrNull<Button>("%NewGameBtn") is { } newBtn)
            newBtn.Pressed += OnNewGame;

        ApplyProfileSwitchStyle();
    }

    private void UnbindBlueprintToolbar()
    {
        if (GetNodeOrNull<Button>("%ProfileBtn1") is { } btn1)
            btn1.Pressed -= OnProfile1Pressed;
        if (GetNodeOrNull<Button>("%ProfileBtn2") is { } btn2)
            btn2.Pressed -= OnProfile2Pressed;
        if (GetNodeOrNull<Button>("%ProfileBtn3") is { } btn3)
            btn3.Pressed -= OnProfile3Pressed;
        if (GetNodeOrNull<Button>("%NewGameBtn") is { } newBtn)
            newBtn.Pressed -= OnNewGame;
    }

    private void OnProfile1Pressed() => OnSwitchRules(Key.Key1);
    private void OnProfile2Pressed() => OnSwitchRules(Key.Key2);
    private void OnProfile3Pressed() => OnSwitchRules(Key.Key3);

    private void SetActiveProfileIndicator(string profileId)
    {
        _activeProfileId = profileId;
        ApplyProfileSwitchStyle();
    }

    private void ApplyProfileSwitchStyle()
    {
        _segmentActiveStyle ??= CreateSegmentStyle(_pureWhiteColor, _pureWhiteColor);
        _segmentIdleStyle ??= CreateSegmentStyle(_kleinBlueColor, _pureWhiteColor);
        _segmentHoverStyle ??= CreateSegmentStyle(Color.FromHtml("2252e6"), _electricCyanColor);

        StyleProfileButton("%ProfileBtn1", string.Equals(_activeProfileId, "classic4_endless", StringComparison.Ordinal));
        StyleProfileButton("%ProfileBtn2", string.Equals(_activeProfileId, "classic4_100", StringComparison.Ordinal));
        StyleProfileButton("%ProfileBtn3", string.Equals(_activeProfileId, "eight_way_endless", StringComparison.Ordinal));
    }

    private void StyleProfileButton(string nodePath, bool active)
    {
        if (GetNodeOrNull<Button>(nodePath) is not { } button)
            return;

        if (active)
        {
            button.AddThemeStyleboxOverride("normal", _segmentActiveStyle!);
            button.AddThemeStyleboxOverride("hover", _segmentActiveStyle!);
            button.AddThemeStyleboxOverride("pressed", _segmentActiveStyle!);
            button.AddThemeColorOverride("font_color", _kleinBlueColor);
            button.AddThemeColorOverride("font_hover_color", _kleinBlueColor);
            button.AddThemeColorOverride("font_focus_color", _kleinBlueColor);
            button.AddThemeColorOverride("font_pressed_color", _kleinBlueColor);
        }
        else
        {
            button.AddThemeStyleboxOverride("normal", _segmentIdleStyle!);
            button.AddThemeStyleboxOverride("hover", _segmentHoverStyle!);
            button.AddThemeStyleboxOverride("pressed", _segmentActiveStyle!);
            button.AddThemeColorOverride("font_color", _pureWhiteColor);
            button.AddThemeColorOverride("font_hover_color", _electricCyanColor);
            button.AddThemeColorOverride("font_focus_color", _pureWhiteColor);
            button.AddThemeColorOverride("font_pressed_color", _kleinBlueColor);
        }
    }

    private static StyleBoxFlat CreateSegmentStyle(Color fill, Color border) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = 2,
        BorderWidthTop = 2,
        BorderWidthRight = 2,
        BorderWidthBottom = 2,
        ContentMarginLeft = 18f,
        ContentMarginTop = 6f,
        ContentMarginRight = 18f,
        ContentMarginBottom = 6f,
        AntiAliasing = false
    };

    private void UpdateBlueprintHud(ChessboardView view)
    {
        var (peakTier, occupied, occupiedMask, activeTierMask) = CollectBoardMetrics(view);

        if (view.Remaining >= 0)
        {
            _activeProfileId = "classic4_100";
            ApplyProfileSwitchStyle();
        }

        UpdateTelemetryLabels(view, peakTier, occupied);
        UpdateTelemetryMeters(view, peakTier, occupiedMask, activeTierMask);
    }

    private static (int PeakTier, int Occupied, int OccupiedMask, int ActiveTierMask) CollectBoardMetrics(ChessboardView view)
    {
        var peakTier = 0;
        var occupied = 0;
        var occupiedMask = 0;
        var activeTierMask = 0;

        for (var i = 0; i < view.Cells.Length; i++)
        {
            var value = view.Cells[i];
            if (value <= 0)
                continue;

            occupied++;
            if (i < 31)
                occupiedMask |= 1 << i;

            if (value > peakTier)
                peakTier = value;

            var tierIdx = TierIndexOf(value);
            if (tierIdx >= 0)
                activeTierMask |= 1 << tierIdx;
        }

        return (peakTier, occupied, occupiedMask, activeTierMask);
    }

    private void UpdateTelemetryLabels(ChessboardView view, int peakTier, int occupied)
    {
        if (GetNodeOrNull<Label>("%MaxTierValue") is { } maxTierLabel)
        {
            maxTierLabel.Text = peakTier.ToString(CultureInfo.InvariantCulture);
            maxTierLabel.AddThemeColorOverride("font_color", peakTier >= 2048 ? _electricCyanColor : _pureWhiteColor);
        }

        if (GetNodeOrNull<Label>("%MovesValue") is { } movesLabel)
        {
            movesLabel.Text = view.Remaining < 0 ? "INF" : view.Remaining.ToString(CultureInfo.InvariantCulture);
            movesLabel.AddThemeColorOverride("font_color",
                view.Remaining is >= 0 and <= 10 ? _electricCyanColor : _pureWhiteColor);
        }

        if (GetNodeOrNull<Label>("%SlotsValue") is { } slotsLabel)
            slotsLabel.Text = $"{occupied:D2}/{view.CellCount:D2}";

        if (GetNodeOrNull<Label>("%SpecLabel") is { } specLabel)
            specLabel.Text = $"{view.Rows}x{view.Cols}";

        if (GetNodeOrNull<Label>("%StatusReadout") is { } statusLabel)
            statusLabel.Text = $"TIER {peakTier:D4} / 2048";
    }

    private void UpdateTelemetryMeters(ChessboardView view, int peakTier, int occupiedMask, int activeTierMask)
    {
        if (GetNodeOrNull<BlueprintVectorWidget>("%PeakMeter") is { } peakMeter)
        {
            var ratio = peakTier <= 0 ? 0f : Mathf.Clamp(Mathf.Log(peakTier) / Mathf.Log(4096f), 0f, 1f);
            peakMeter.SetMeterValue(ratio);
        }

        if (GetNodeOrNull<BlueprintVectorWidget>("%MovesMeter") is { } movesMeter)
            movesMeter.SetMeterValue(view.Remaining < 0 ? 1.0f : Mathf.Clamp(view.Remaining / 100f, 0f, 1f));

        if (GetNodeOrNull<BlueprintVectorWidget>("%SlotsMeter") is { } slotsMeter)
            slotsMeter.SetOccupiedMask(occupiedMask);

        if (GetNodeOrNull<BlueprintVectorWidget>("%TierTimeline") is { } timeline)
            timeline.SetTierState(peakTier, activeTierMask);
    }

    private static int TierIndexOf(int value)
    {
        var idx = 0;
        var cur = 2;
        while (idx < 12)
        {
            if (cur == value)
                return idx;
            cur *= 2;
            idx++;
        }

        return value > 4096 ? 11 : -1;
    }
}
