using System.Reflection;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.ui.chessboard.tile;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Rule;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class ChessboardSwipeNativeTest : INativeTest
{
    public string Name => "ChessboardSwipe.GuiRelease";

    public async Task RunAsync(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(512, 512) });
        context.Runner.AddChild(viewport);
        viewport.NotifyMouseEntered();
        var page = context.AddNode(new ChessboardSwipeTestPage { Size = new Vector2(512, 512) });
        var dispatch = DispatchProxy.Create<IArchitectureContext, CommandProbe>();
        ((IContextAware)page).SetContext(dispatch);
        viewport.AddChild(page);
        var cell = new Button { Position = new Vector2(250, 100), Size = new Vector2(128, 128) };
        page.AddChild(cell);
        var tile = context.AddNode(new Tile());
        var player = TileTestResources.AddTile(page, tile);
        var started = 0;
        player.AnimationStarted += _ => started++;
        await context.WaitFrames(2);

        // 空格按钮在棋盘重绘后仍然存活；松开必须解除它的鼠标捕获。
        Move(viewport, new Vector2(280, 140), Vector2.Zero);
        Button(viewport, new Vector2(280, 140), pressed: true);
        Move(viewport, new Vector2(340, 140), new Vector2(60, 0), MouseButtonMask.Left);
        Button(viewport, new Vector2(340, 140), pressed: false);
        await context.WaitFrames(1);
        context.Equal(1, ((CommandProbe)(object)dispatch).MoveCount, "swipe dispatches one move");
        context.False(cell.ButtonPressed, "swipe releases the persistent cell button");

        Move(viewport, new Vector2(80, 140), new Vector2(-260, 0));
        Move(viewport, new Vector2(102, 140), new Vector2(22, 0));
        await context.WaitFrames(1);
        context.Equal(1, started, "tile receives GUI motion after a swipe from an empty cell");

        using var key = new InputEventKey { Keycode = Key.Right, Pressed = true };
        viewport.PushInput(key, inLocalCoords: true);
        context.Equal(2, ((CommandProbe)(object)dispatch).MoveCount, "keyboard still dispatches a move");
        context.True(viewport.IsInputHandled(), "keyboard move remains consumed");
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

    public class CommandProbe : DispatchProxy
    {
        public int MoveCount { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (string.Equals(targetMethod?.Name, nameof(IArchitectureContext.SendCommandAsync), StringComparison.Ordinal)
                && args?[0] is MoveCommand)
            {
                MoveCount++;
                return Task.CompletedTask;
            }

            throw new InvalidOperationException($"Unexpected context call: {targetMethod?.Name}");
        }
    }
}
