using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.framework.command;
using Bladesmith2048.scripts.enums.move_direction;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    /// <summary>
    ///     方向键/WASD/QEZC 移动，R 重开，数字键 1/2/3 切换规则（仅开发环境），鼠标拖拽滑动（8 向）。
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            var direction = key.Keycode switch
            {
                Key.Left or Key.A => MoveDirection.Left,
                Key.Right or Key.D => MoveDirection.Right,
                Key.Up or Key.W => MoveDirection.Up,
                Key.Down or Key.S => MoveDirection.Down,
                Key.Q => MoveDirection.LeftUp,
                Key.E => MoveDirection.RightUp,
                Key.Z => MoveDirection.LeftDown,
                Key.C => MoveDirection.RightDown,
                _ => (MoveDirection?)null
            };

            if (direction is { } value)
            {
                TryMove(value);
                GetViewport().SetInputAsHandled();
            }
            else if (key.Keycode == Key.R)
                OnNewGame();
            else if (key.Keycode is Key.Key1 or Key.Key2 or Key.Key3)
                OnSwitchRules(key.Keycode);
            return;
        }

        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            if (button.Pressed)
                _dragStart = button.Position;
            else if (_dragStart is { } start)
            {
                _dragStart = null;
                // 松开仍交给 GUI，解除起点按钮的鼠标捕获。
                ResolveSwipe(start, button.Position);
            }
        }
    }

    private void TryMove(MoveDirection direction)
    {
        if (_moveRequestPending || _activeMove is not null || _renderQueue.Count > 0)
        {
            _queuedDirection = direction;
            return;
        }

        _moveRequestPending = true;
        _ = SendMoveAsync(direction);
    }

    private async Task SendMoveAsync(MoveDirection direction)
    {
        try
        {
            await this.SendCommandAsync(new MoveCommand(new MoveCommandInput { Direction = direction }));
        }
        catch (Exception exception)
        {
            _log.Error($"Chessboard move request failed. Direction={direction}", exception);
        }
        finally
        {
            Callable.From(CompleteMoveRequest).CallDeferred();
        }
    }

    private void CompleteMoveRequest()
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
            return;

        _moveRequestPending = false;
        TrySendQueuedMove();
    }

    private void TrySendQueuedMove()
    {
        if (_moveRequestPending || _activeMove is not null || _renderQueue.Count > 0
            || _queuedDirection is not { } direction)
            return;

        _queuedDirection = null;
        TryMove(direction);
    }

    /// <summary>拖拽方向映射成 8 向：与主轴夹角小于 22.5° 算正向，否则算斜向。</summary>
    private void ResolveSwipe(Vector2 start, Vector2 end)
    {
        var delta = end - start;
        if (delta.Length() < SwipeThreshold)
            return;

        var horizontal = delta.X > 0 ? MoveDirection.Right : MoveDirection.Left;
        var vertical = delta.Y > 0 ? MoveDirection.Down : MoveDirection.Up;

        var minor = Mathf.Min(Mathf.Abs(delta.X), Mathf.Abs(delta.Y));
        var major = Mathf.Max(Mathf.Abs(delta.X), Mathf.Abs(delta.Y));
        TryMove(minor / major < 0.414f
            ? (Mathf.Abs(delta.X) > Mathf.Abs(delta.Y) ? horizontal : vertical)
            : Diagonal(horizontal, vertical));
    }

    private static MoveDirection Diagonal(MoveDirection horizontal, MoveDirection vertical) =>
        (horizontal, vertical) switch
        {
            (MoveDirection.Right, MoveDirection.Down) => MoveDirection.RightDown,
            (MoveDirection.Right, _) => MoveDirection.RightUp,
            (_, MoveDirection.Down) => MoveDirection.LeftDown,
            _ => MoveDirection.LeftUp
        };

    private void OnNewGame()
    {
        this.SendCommandDetached(new NewGameCommand(), _log);
    }

    /// <summary>开发环境规则切换：1 = 4 向无限，2 = 4 向 100 次，3 = 8 向无限。</summary>
    private void OnSwitchRules(Key key)
    {
        var profileId = key switch
        {
            Key.Key1 => "classic4_endless",
            Key.Key2 => "classic4_100",
            _ => "eight_way_endless"
        };

        SetActiveProfileIndicator(profileId);
        this.SendCommandDetached(
            new SetChessboardRulesCommand(new SetChessboardRulesCommandInput { ProfileId = profileId }), _log);
    }
}
