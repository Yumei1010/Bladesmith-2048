using GFramework.Godot.Extensions;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.framework.events;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    /// <summary>订阅棋盘变化事件；页面退出树时自动退订。</summary>
    private void RegisterEvents()
    {
        this.RegisterEvent(ChannelConstants.Gameplay, (ChessboardChangedEvent e) => QueueRender(e))
            .UnRegisterWhenNodeExitTree(this);
    }

    /// <summary>
    ///     事件可能来自命令的异步续体（池线程），节点操作统一回主线程执行。
    /// </summary>
    private void QueueRender(ChessboardChangedEvent @event)
    {
        Callable.From(() => ReceiveView(@event)).CallDeferred();
    }

    private void ReceiveView(ChessboardChangedEvent @event)
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
            return;

        if (@event.PreviousView is null)
        {
            _renderQueue.Clear();
            _queuedDirection = null;
            CancelActiveMove();
        }

        _renderQueue.Enqueue(@event);
        FlushRender();
    }

    private void FlushRender()
    {
        if (_tileScene is null || _activeMove is not null)
            return;

        while (_renderQueue.TryDequeue(out var @event))
        {
            if (CanAnimateMove(@event))
            {
                BeginMove(@event);
                return;
            }

            Render(@event.View);
        }

        TrySendQueuedMove();
    }
}
