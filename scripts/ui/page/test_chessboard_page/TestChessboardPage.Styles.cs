using Bladesmith2048.scripts.cqrs.chessboard.query.result;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    private static readonly StringName PanelSizeParam = new("panel_size");

    private static readonly Color CalmTealColor = Color.FromHtml("4c9888");
    private static readonly Color WarmAmberColor = Color.FromHtml("c9842c");
    private static readonly Color SoftCoralAlertColor = Color.FromHtml("c85a62");

    private void SyncBlueprintBackground()
    {
        if (GetNodeOrNull<Panel>("%BackgroundPanel") is not { Material: ShaderMaterial shaderMaterial } background)
            return;

        var panelSize = background.Size.IsZeroApprox() ? Size : background.Size;
        if (!panelSize.IsZeroApprox())
            shaderMaterial.SetShaderParameter(PanelSizeParam, panelSize);
    }

    private void UpdateBlueprintHud(ChessboardView view)
    {
        var peakTier = 0;
        var occupied = 0;
        foreach (var value in view.Cells)
        {
            if (value <= 0)
                continue;

            occupied++;
            if (value > peakTier)
                peakTier = value;
        }

        if (GetNodeOrNull<Label>("%MaxTierValue") is { } maxTierLabel)
        {
            maxTierLabel.Text = peakTier > 0 ? peakTier.ToString() : "0";
            maxTierLabel.AddThemeColorOverride("font_color", PeakTierColor(peakTier));
        }

        if (GetNodeOrNull<Label>("%MovesValue") is { } movesLabel)
        {
            if (view.Remaining < 0)
            {
                movesLabel.Text = "INF";
                movesLabel.AddThemeColorOverride("font_color", CalmTealColor);
            }
            else
            {
                movesLabel.Text = view.Remaining.ToString();
                movesLabel.AddThemeColorOverride("font_color",
                    view.Remaining <= 10 ? SoftCoralAlertColor : WarmAmberColor);
            }
        }

        if (GetNodeOrNull<Label>("%SlotsValue") is { } slotsLabel)
            slotsLabel.Text = $"{occupied:D2}/{view.CellCount:D2}";

        if (GetNodeOrNull<Label>("%SpecLabel") is { } specLabel)
            specLabel.Text = $"{view.Rows}x{view.Cols} Forge Board";
    }

    private static Color PeakTierColor(int peakTier) => peakTier switch
    {
        >= 2048 => Color.FromHtml("4891b0"),
        >= 1024 => CalmTealColor,
        >= 128 => WarmAmberColor,
        >= 16 => Color.FromHtml("c76f50"),
        _ => Color.FromHtml("3f3a34")
    };
}
