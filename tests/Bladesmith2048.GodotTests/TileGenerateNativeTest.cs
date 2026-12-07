using Bladesmith2048.scripts.ui.chessboard.tile;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class TileGenerateNativeTest : INativeTest
{
    public string Name => "TileGenerate.PriorityAndLifecycle";

    public async Task RunAsync(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(512, 512) });
        context.Runner.AddChild(viewport);
        viewport.NotifyMouseEntered();
        var tile = context.AddNode(new Tile());
        var player = TileTestResources.AddTile(viewport, tile);
        await context.WaitFrames(2);
        VerifyHoverPriority(context, viewport, tile, player);
        await VerifyConcurrentSlide(context, tile, player);
        VerifyCleanup(context, viewport, tile, player);
    }

    private static void VerifyHoverPriority(
        NativeTestContext context, SubViewport viewport, Tile tile, AnimationPlayer player)
    {
        tile.PlayGenerateAnimation();
        context.Equal("tile_generate", player.CurrentAnimation.ToString(), "existing generation resource is selected");
        context.True(tile.OffsetTransformScale.IsZeroApprox(), "first key is applied before the first rendered frame");
        player.Advance(player.GetAnimation("tile_generate").Length * 0.25);
        context.False(tile.OffsetTransformScale.IsZeroApprox(), "existing curve grows the tile");
        tile.PlayJelly();
        Motion(viewport, new Vector2(80, 140), Vector2.Zero);
        Motion(viewport, new Vector2(140, 140), new Vector2(60, 0));
        context.Equal("tile_generate", player.CurrentAnimation.ToString(), "hover and manual jelly do not interrupt generation");

        player.Advance(player.GetAnimation("tile_generate").Length + 0.01);
        context.Equal(Vector2.One, tile.OffsetTransformScale, "authored final key restores the normal scale");
        Motion(viewport, new Vector2(140, 142), new Vector2(0, 2));
        context.Equal("tile_hover_v", player.CurrentAnimation.ToString(), "pending hover resumes after generation");
    }

    private static async Task VerifyConcurrentSlide(NativeTestContext context, Tile tile, AnimationPlayer player)
    {
        tile.PlayGenerateAnimation();
        var target = new Vector2(280, 100);
        var slide = tile.SlideToAsync(target);
        await context.WaitFrames(3);
        context.Equal("tile_generate", player.CurrentAnimation.ToString(), "position tween does not replace the scale animation");
        await context.WaitSeconds(player.GetAnimation("tile_generate").Length + 0.05);
        context.True(await slide, "slide completes while generation is active");
        context.Equal(target, tile.Position, "slide reaches its target");
        context.Equal(Vector2.One, tile.OffsetTransformScale, "generation finishes at normal scale");
    }

    private static void VerifyCleanup(
        NativeTestContext context, SubViewport viewport, Tile tile, AnimationPlayer player)
    {
        tile.PlayGenerateAnimation();
        player.Advance(player.GetAnimation("tile_generate").Length * 0.25);
        tile.Hide();
        context.False(player.IsPlaying(), "hiding stops generation");
        context.Equal(Vector2.One, tile.OffsetTransformScale, "hiding clears partial generation scale");
        tile.Show();
        tile.PlayGenerateAnimation();
        viewport.RemoveChild(tile);
        context.False(player.IsPlaying(), "tree exit stops generation");
        context.Equal(Vector2.One, tile.OffsetTransformScale, "tree exit restores the scale baseline");
    }

    private static void Motion(SubViewport viewport, Vector2 position, Vector2 relative)
    {
        using var motion = new InputEventMouseMotion { Position = position, GlobalPosition = position, Relative = relative };
        viewport.PushInput(motion, inLocalCoords: true);
    }
}
