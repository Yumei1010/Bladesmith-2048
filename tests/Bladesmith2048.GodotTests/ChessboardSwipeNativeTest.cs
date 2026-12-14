using System.Reflection;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.ui.chessboard.tile;
using Bladesmith2048.scripts.ui.page.test_chessboard_page;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Rule;
using Godot;

namespace Bladesmith2048.GodotTests;

public sealed class ChessboardSwipeNativeTest : INativeTest
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    public string Name => "ChessboardSwipe.GuiRelease";

    public async Task RunAsync(NativeTestContext context)
    {
        var viewport = context.AddNode(new SubViewport { Size = new Vector2I(512, 512) });
        context.Runner.AddChild(viewport);
        viewport.NotifyMouseEntered();
        var page = context.AddNode(new ChessboardSwipeTestPage { Size = new Vector2(512, 512) });
        var dispatch = DispatchProxy.Create<IArchitectureContext, CommandProbe>();
        var probe = (CommandProbe)(object)dispatch;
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
        context.Equal(1, probe.MoveCount, "swipe dispatches one move");
        context.False(cell.ButtonPressed, "swipe releases the persistent cell button");

        Move(viewport, new Vector2(80, 140), new Vector2(-260, 0));
        Move(viewport, new Vector2(102, 140), new Vector2(22, 0));
        await context.WaitFrames(1);
        context.Equal(1, started, "tile receives GUI motion after a swipe from an empty cell");

        // 未收到匹配 RequestId 的结果事件前，请求态保持锁定，不放行二次命令
        DeliverResult(page, "req-unrelated", OperationOutcome.Applied);
        using (var bufferedKey = new InputEventKey { Keycode = Key.Up, Pressed = true })
            viewport.PushInput(bufferedKey, inLocalCoords: true);
        context.Equal(1, probe.MoveCount, "unrelated request result must not release pending move lock");

        // 收到匹配首步 RequestId 的结果事件后解除等待，并自动发出缓存的下一步移动
        DeliverResult(page, probe.LastMoveRequestId!, OperationOutcome.Applied);
        context.Equal(2, probe.MoveCount, "matching request result releases lock and flushes buffered move");

        // 解除第二步等待后，新的键盘方向键立即发出第三步移动
        DeliverResult(page, probe.LastMoveRequestId!, OperationOutcome.NoChange);
        using var key = new InputEventKey { Keycode = Key.Right, Pressed = true };
        viewport.PushInput(key, inLocalCoords: true);
        context.Equal(3, probe.MoveCount, "keyboard dispatches next move after result event clears pending state");
        context.True(viewport.IsInputHandled(), "keyboard move remains consumed");
    }

    private static void DeliverResult(TestChessboardPage page, string requestId, OperationOutcome outcome)
    {
        var method = typeof(TestChessboardPage).GetMethod("ReceiveRequestResult", PrivateInstance)!;
        method.Invoke(page,
        [
            new ChessboardRequestResultEvent
            {
                RequestId = requestId,
                Operation = nameof(MoveChessboardCommand),
                Outcome = outcome
            }
        ]);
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

        public string? LastMoveRequestId { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (string.Equals(targetMethod?.Name, nameof(IArchitectureContext.SendCommandAsync), StringComparison.Ordinal)
                && args?[0] is MoveChessboardCommand moveCommand)
            {
                MoveCount++;
                LastMoveRequestId = moveCommand.RequestId;
                return Task.CompletedTask;
            }

            throw new InvalidOperationException($"Unexpected context call: {targetMethod?.Name}");
        }
    }
}
