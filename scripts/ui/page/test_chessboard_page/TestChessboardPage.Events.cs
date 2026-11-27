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
    /// <remarks>多次事件只保留最新一帧，避免同一帧内重复重绘。</remarks>
    private void QueueRender(ChessboardChangedEvent @event)
    {
        _pending = @event;
        Callable.From(FlushRender).CallDeferred();
    }

    private void FlushRender()
    {
        if (_pending is not { } @event)
            return;

        _pending = null;
        Render(@event.View);
    }
}
