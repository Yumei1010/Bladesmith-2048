using System.Collections.Immutable;
using System.Reflection;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.ui.chessboard.grid;
using Bladesmith2048.scripts.ui.chessboard.grid_cell;
using Bladesmith2048.scripts.ui.chessboard.tile;
using Bladesmith2048.scripts.ui.page.test_chessboard_page;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Rule;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class ChessboardSlideNativeTest : INativeTest
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    public string Name => "ChessboardSlide.Presentation";

    public async Task RunAsync(NativeTestContext context)
    {
        var page = CreatePage(context);
        var dispatch = DispatchProxy.Create<IArchitectureContext, ChessboardSwipeNativeTest.CommandProbe>();
        ((IContextAware)page).SetContext(dispatch);
        await VerifyMergeAndBufferedInput(context, page, (ChessboardSwipeNativeTest.CommandProbe)(object)dispatch);
        await VerifyOrderedEvents(context, page);
        await VerifyResetAndResize(context, page);
        VerifySnapshotVersionGuard(context, page);

        var before = Field<ChessboardView>(page, "_displayedView");
        var after = View((12, 16), (3, 2), (4, 2));
        Apply(page, Move(before, after, new(0, 12, false), new(3, 3, false)));
        page.QueueFree();
        await context.WaitSeconds(0.3);
        context.False(GodotObject.IsInstanceValid(page), "exit cancels presentation without a delayed rebuild");
    }

    private static async Task VerifyMergeAndBufferedInput(
        NativeTestContext context, ChessboardSwipeTestPage page, ChessboardSwipeNativeTest.CommandProbe dispatch)
    {
        var before = View((1, 2), (3, 2));
        Apply(page, new ChessboardChangedEvent { View = before });
        var source = Tiles(page)[1]!;
        var consumed = Tiles(page)[3]!;
        context.Equal("tile_generate", source.GetNode<AnimationPlayer>("AnimationPlayer").CurrentAnimation.ToString(),
            "initial tiles play generation animation");
        context.True(source.OffsetTransformScale.IsZeroApprox(), "initial tile starts at the authored first frame");
        var survivorGenerations = 0;
        source.GetNode<AnimationPlayer>("AnimationPlayer").AnimationStarted += animation =>
        {
            if (animation == "tile_generate")
                survivorGenerations++;
        };
        var start = source.Position;
        var after = View((0, 4), (7, 2));
        Apply(page, Move(before, after, new(1, 0, false), new(3, 0, true)));
        context.True(ReferenceEquals(source, Tiles(page)[0]), "slide retains the source instance");
        context.Equal(2, Layer(page).GetChildCount(), "spawn waits for slide completion");
        context.Equal("2", source.Text, "merge value waits for arrival");

        var viewport = page.GetViewport();
        foreach (var keycode in new[] { Key.Left, Key.Up, Key.Down })
        {
            using var key = new InputEventKey { Keycode = keycode, Pressed = true };
            viewport.PushInput(key, inLocalCoords: true);
        }

        context.Equal(0, dispatch.MoveCount, "animation buffers input before sending another command");
        context.Equal(MoveDirection.Down, Field<MoveDirection?>(page, "_queuedDirection"), "last direction wins");
        await context.WaitFrames(3);
        context.True(source.Position.X < start.X && source.Position.X > 10, "page uses a real position tween");
        await context.WaitSeconds(0.25);
        context.Equal("4", source.Text, "survivor receives the merged value");
        context.False(GodotObject.IsInstanceValid(consumed), "consumed instance is released after arrival");
        context.Equal("2", Tiles(page)[7]!.Text, "spawn appears after arrival");
        context.Equal("tile_generate", Tiles(page)[7]!.GetNode<AnimationPlayer>("AnimationPlayer").CurrentAnimation.ToString(),
            "new spawn plays generation after the slide");
        context.Equal(0, survivorGenerations, "merge does not replay generation on the survivor");
        context.Equal(1, dispatch.MoveCount, "only one buffered move is sent");
    }

    private static async Task VerifyOrderedEvents(NativeTestContext context, ChessboardSwipeTestPage page)
    {
        var before = Field<ChessboardView>(page, "_displayedView");
        var source = Tiles(page)[0]!;
        var middle = View((12, 4), (7, 2), (8, 2));
        var after = View((15, 4), (7, 2), (8, 2), (1, 2));
        Apply(page, Move(before, middle, new(0, 12, false), new(7, 7, false)));
        Apply(page, Move(middle, after, new(12, 15, false), new(7, 7, false), new(8, 8, false)));
        await context.WaitSeconds(0.5);
        context.True(ReferenceEquals(source, Tiles(page)[15]), "queued moves retain identity through both destinations");
        context.True(after.Cells.SequenceEqual(Field<ChessboardView>(page, "_displayedView").Cells),
            "queued events finish in order without dropping a transition");
        context.Equal(4, Layer(page).GetChildCount(), "both queued spawns are presented");
    }

    private static async Task VerifyResetAndResize(NativeTestContext context, ChessboardSwipeTestPage page)
    {
        var before = Field<ChessboardView>(page, "_displayedView");
        Apply(page, Move(before, View((12, 4), (7, 2), (8, 2), (1, 2), (2, 2)),
            new(15, 12, false), new(7, 7, false), new(8, 8, false), new(1, 1, false)));
        var reset = View((5, 16));
        Apply(page, new ChessboardChangedEvent { View = reset });
        await context.WaitSeconds(0.3);
        context.Equal(1, Layer(page).GetChildCount(), "new game interrupts the old presentation");
        context.Equal("16", Tiles(page)[5]!.Text, "old callbacks cannot overwrite a reset");

        var source = Tiles(page)[5]!;
        Apply(page, Move(reset, View((0, 16), (3, 2)), new ChessboardTileMovement(5, 0, false)));
        var board = Field<Grid>(page, "Board");
        foreach (var cell in board.Cells)
            cell.Position += new Vector2(25, 20);
        Invoke(page, "OnResized");
        await context.WaitSeconds(0.3);
        context.Equal(board.Cells[0].GlobalPosition - Layer(page).GlobalPosition, source.Position,
            "resize completes the move at its new layout position");
        context.Equal(2, Layer(page).GetChildCount(), "resize also completes the pending spawn");
    }

    private static void VerifySnapshotVersionGuard(NativeTestContext context, ChessboardSwipeTestPage page)
    {
        var current = View(stateVersion: 12, (0, 16), (3, 2));
        Apply(page, new ChessboardChangedEvent { View = current });
        context.Equal("16", Tiles(page)[0]!.Text, "newer version event renders normally");

        // 模拟初始化期迟到的旧版本快照：StateVersion=11 < _lastAppliedVersion=12 必须丢弃
        SetField(page, "_pendingSnapshotRequestId", "req-stale-snap");
        Invoke(page, "ReceiveSnapshot", new ChessboardSnapshotReadyEvent
        {
            RequestId = "req-stale-snap",
            StateVersion = 11,
            ProfileId = ChessboardProfile.Classic4Endless.Id,
            View = View(stateVersion: 11, (5, 32))
        });

        context.Equal("16", Tiles(page)[0]!.Text, "stale snapshot must not overwrite newer board state");
        context.True(Tiles(page)[5] is null, "stale snapshot tiles must not be created");
    }

    private static ChessboardSwipeTestPage CreatePage(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(1000, 800) });
        context.Runner.AddChild(viewport);
        var page = context.AddNode(new ChessboardSwipeTestPage { Size = new Vector2(1000, 800) });
        var layer = new Control { Name = "TileLayer", MouseFilter = Control.MouseFilterEnum.Ignore };
        page.AddChild(layer);
        // Grid 仅提供真实格子节点，跳过依赖游戏架构的 _Ready。
        var board = context.AddNode(new Grid());
        var positions = new Vector2[16];
        for (var index = 0; index < positions.Length; index++)
        {
            positions[index] = new Vector2(10 + index % 4 * 144, 10 + index / 4 * 144);
            var cell = new GridCell { Position = positions[index], Size = new Vector2(128, 128) };
            page.AddChild(cell);
            typeof(Grid).GetField($"GridCell{index / 4 + 1}{index % 4 + 1}", PrivateInstance)!.SetValue(board, cell);
        }

        SetField(page, "Board", board);
        SetField(page, "TileLayer", layer);
        SetField(page, "_positions", positions);
        SetField(page, "_tileScene", CreateTileScene());
        viewport.AddChild(page);
        return page;
    }

    private static PackedScene CreateTileScene()
    {
        using var template = new Tile { Size = new Vector2(128, 128), SlideDuration = 0.2 };
        template.AddThemeStyleboxOverride("normal", new StyleBoxFlat());
        var player = TileTestResources.CreateAnimationPlayer();
        template.AddChild(player);
        player.Owner = template;
        var scene = new PackedScene();
        var error = scene.Pack(template);
        if (error != Error.Ok)
            throw new InvalidOperationException($"Failed to pack test tile: {error}");
        template.Free();
        return scene;
    }

    private static ChessboardView View(params (int Index, int Value)[] tiles) =>
        View(stateVersion: 0, tiles);

    private static ChessboardView View(long stateVersion, params (int Index, int Value)[] tiles)
    {
        var cells = new int[16];
        foreach (var tile in tiles)
            cells[tile.Index] = tile.Value;
        return new ChessboardView
        {
            Rows = 4,
            Cols = 4,
            Cells = [.. cells],
            Remaining = -1,
            StateVersion = stateVersion
        };
    }

    private static ChessboardChangedEvent Move(ChessboardView before, ChessboardView after,
        params ChessboardTileMovement[] movements) => new()
        { View = after, PreviousView = before, Movements = [.. movements] };

    private static Tile?[] Tiles(TestChessboardPage page) => Field<Tile?[]>(page, "_tiles");
    private static Control Layer(TestChessboardPage page) => Field<Control>(page, "TileLayer");
    private static void Apply(TestChessboardPage page, ChessboardChangedEvent @event) => Invoke(page, "ReceiveView", @event);
    private static void Invoke(TestChessboardPage page, string method, params object[] arguments) =>
        typeof(TestChessboardPage).GetMethod(method, PrivateInstance)!.Invoke(page, arguments);
    private static T Field<T>(TestChessboardPage page, string field) =>
        (T)typeof(TestChessboardPage).GetField(field, PrivateInstance)!.GetValue(page)!;
    private static void SetField(TestChessboardPage page, string field, object value) =>
        typeof(TestChessboardPage).GetField(field, PrivateInstance)!.SetValue(page, value);
}
