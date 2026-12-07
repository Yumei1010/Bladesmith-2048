using Bladesmith2048.scripts.ui.chessboard.tile;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class TileSlideNativeTest : INativeTest
{
    public string Name => "TileSlide.TweenAndLifecycle";

    public async Task RunAsync(NativeTestContext context)
    {
        var tile = context.AddNode(new Tile { SlideDuration = 0.15 });
        TileTestResources.AddTile(context.Runner, tile);
        var start = tile.Position;
        var target = start + new Vector2(200, 100);
        var slide = tile.SlideToAsync(target);
        await context.WaitFrames(3);
        context.False(slide.IsCompleted, "slide lasts more than a frame");
        context.True(tile.Position.X > start.X && tile.Position.X < target.X, "native tween interpolates position");
        await context.WaitSeconds(0.2);
        context.True(await slide, "slide completes normally");
        context.Equal(target, tile.Position, "slide reaches its exact target");

        var superseded = tile.SlideToAsync(Vector2.Zero);
        var replacement = tile.SlideToAsync(new Vector2(150, 200));
        context.False(await superseded, "replacement settles the cancelled wait");
        await context.WaitSeconds(0.2);
        context.True(await replacement, "replacement completes");
        context.Equal(new Vector2(150, 200), tile.Position, "old tween cannot overwrite replacement");

        var hidden = tile.SlideToAsync(Vector2.Zero);
        tile.Hide();
        context.False(await hidden, "hiding settles the slide");
        tile.Show();
        var exiting = tile.SlideToAsync(Vector2.Zero);
        context.Runner.RemoveChild(tile);
        context.False(await exiting, "tree exit settles the slide");

        var instant = context.AddNode(new Tile { SlideDuration = 0 });
        TileTestResources.AddTile(context.Runner, instant);
        context.True(await instant.SlideToAsync(target), "zero duration settles immediately");
        context.Equal(target, instant.Position, "zero duration snaps to the target");
    }
}
