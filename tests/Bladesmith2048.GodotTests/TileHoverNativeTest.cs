using Bladesmith2048.scripts.ui.chessboard.tile;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class TileHoverNativeTest : INativeTest
{
    public string Name => "TileHover.DirectionAndLifecycle";

    public async Task RunAsync(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(512, 512) });
        context.Runner.AddChild(viewport);
        viewport.NotifyMouseEntered();

        var tile = context.AddNode(new Tile());
        var player = TileTestResources.AddTile(viewport, tile);
        var started = new List<string>();
        player.AnimationStarted += animation => started.Add(animation.ToString());
        await context.WaitFrames(2);

        await VerifyDirectionSelection(context, viewport, tile, player, started);
        await VerifyLifecycle(context, viewport, tile, player, started);
        await VerifyRebuiltTiles(context);
    }

    private static async Task VerifyDirectionSelection(
        NativeTestContext context, SubViewport viewport, Tile tile,
        AnimationPlayer player, List<string> started)
    {
        Move(viewport, new Vector2(80, 140), Vector2.Zero);
        Move(viewport, new Vector2(102, 140), new Vector2(22, 0));
        await context.WaitFrames(1);
        context.Equal("tile_hover_h", player.CurrentAnimation.ToString(), "horizontal entry selects existing H animation");
        context.Equal(1, started.Count, "one animation per entry");
        context.True(tile.OffsetTransformVisualOnly, "hover animation keeps a stable input rectangle");

        player.Advance(player.GetAnimation("tile_hover_h").Length * 0.25);
        context.False(tile.OffsetTransformScale.IsEqualApprox(Vector2.One), "existing H resource deforms the tile");
        Move(viewport, new Vector2(102, 145), new Vector2(0, 5));
        context.True(tile.IsHovered(), "deformed edge remains inside the input rectangle");
        context.Equal(1, started.Count, "direction change within the tile does not restart playback");

        Move(viewport, new Vector2(80, 140), new Vector2(-22, -5));
        Move(viewport, new Vector2(102, 140), new Vector2(22, 0));
        await context.WaitFrames(1);
        context.Equal(2, started.Count, "quick same-axis reentry restarts playback");

        await context.WaitSeconds(player.GetAnimation("tile_hover_h").Length + 0.05);
        Move(viewport, new Vector2(104, 145), new Vector2(2, 0));
        await context.WaitFrames(1);
        context.Equal(2, started.Count, "motion and natural completion do not rearm hover");
        context.True(tile.IsHovered(), "edge pointer stays hovered during visual deformation");

        Move(viewport, new Vector2(140, 80), new Vector2(36, -65));
        Move(viewport, new Vector2(140, 102), new Vector2(0, 22));
        await context.WaitFrames(1);
        context.Equal("tile_hover_v", player.CurrentAnimation.ToString(), "reentry selects existing V animation");
        context.Equal(3, started.Count, "exit rearms direction selection");

        Move(viewport, new Vector2(80, 140), new Vector2(-60, 38));
        Move(viewport, new Vector2(102, 140), Vector2.Zero);
        await context.WaitFrames(1);
        context.Equal(3, started.Count, "zero relative motion does not select a direction");
        Move(viewport, new Vector2(104, 142), new Vector2(2, 2));
        await context.WaitFrames(1);
        context.Equal("tile_hover_h", player.CurrentAnimation.ToString(), "diagonal tie selects horizontal");
        context.Equal(4, started.Count, "first nonzero motion completes pending entry");
    }

    private static async Task VerifyLifecycle(
        NativeTestContext context, SubViewport viewport, Tile tile,
        AnimationPlayer player, List<string> started)
    {
        tile.Hide();
        context.False(player.IsPlaying(), "hiding stops interaction animation");
        context.Equal(Vector2.One, tile.OffsetTransformScale, "hiding restores visual baseline");
        tile.Show();
        tile.Disabled = true;
        Move(viewport, new Vector2(80, 140), new Vector2(-24, -2));
        Move(viewport, new Vector2(102, 140), new Vector2(22, 0));
        await context.WaitFrames(1);
        context.Equal(4, started.Count, "disabled tile does not animate");

        tile.Disabled = false;
        Move(viewport, new Vector2(104, 140), new Vector2(2, 0));
        await context.WaitFrames(1);
        context.Equal(5, started.Count, "enabled tile can finish pending direction selection");
        viewport.RemoveChild(tile);
        context.False(player.IsPlaying(), "tree exit stops animation");
        context.Equal(Vector2.One, tile.OffsetTransformScale, "tree exit restores visual baseline");

    }

    private static async Task VerifyRebuiltTiles(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(512, 512) });
        context.Runner.AddChild(viewport);
        viewport.NotifyMouseEntered();
        var oldTile = context.AddNode(new Tile());
        TileTestResources.AddTile(viewport, oldTile);
        await context.WaitFrames(2);
        Move(viewport, new Vector2(80, 140), Vector2.Zero);
        Move(viewport, new Vector2(140, 140), new Vector2(60, 0));
        Button(viewport, new Vector2(140, 140), pressed: true);
        Move(viewport, new Vector2(200, 140), new Vector2(60, 0), MouseButtonMask.Left);
        Button(viewport, new Vector2(200, 140), pressed: false);

        oldTile.QueueFree();
        var newTile = context.AddNode(new Tile());
        var player = TileTestResources.AddTile(viewport, newTile);
        var started = 0;
        player.AnimationStarted += _ => started++;
        await context.WaitFrames(2);
        Move(viewport, new Vector2(204, 140), new Vector2(4, 0));
        await context.WaitFrames(1);
        context.Equal(1, started, "replacement under the pointer receives hover");
        Move(viewport, new Vector2(140, 80), new Vector2(-64, -60));
        Move(viewport, new Vector2(140, 102), new Vector2(0, 22));
        await context.WaitFrames(1);
        context.Equal(2, started, "replacement can exit and reenter after the old node is freed");
        context.Equal("tile_hover_v", player.CurrentAnimation.ToString(), "replacement selects vertical animation");
    }

    private static void Button(SubViewport viewport, Vector2 position, bool pressed)
    {
        using var button = new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            Pressed = pressed,
            ButtonMask = pressed ? MouseButtonMask.Left : default
        };
        viewport.PushInput(button, inLocalCoords: true);
    }

    private static void Move(
        SubViewport viewport, Vector2 position, Vector2 relative, MouseButtonMask buttons = default)
    {
        using var motion = new InputEventMouseMotion
        {
            Position = position,
            GlobalPosition = position,
            Relative = relative,
            ButtonMask = buttons
        };
        viewport.PushInput(motion, inLocalCoords: true);
    }
}
