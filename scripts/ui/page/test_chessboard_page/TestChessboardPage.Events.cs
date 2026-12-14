using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.godot;
using GFramework.Godot.Extensions;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    /// <summary>订阅棋盘快照、变化、规则与请求结果事件；页面退出树时自动退订。</summary>
    private void RegisterEvents(int session)
    {
        this.RegisterEvent(
                ChannelConstants.Gameplay,
                (ChessboardSnapshotReadyEvent e) =>
                    MainThread.PostIfValid(this, () => _pageSessionId == session, () => ReceiveSnapshot(e)))
            .UnRegisterWhenNodeExitTree(this);

        this.RegisterEvent(
                ChannelConstants.Gameplay,
                (ChessboardChangedEvent e) =>
                    MainThread.PostIfValid(this, () => _pageSessionId == session, () => ReceiveView(e)))
            .UnRegisterWhenNodeExitTree(this);

        this.RegisterEvent(
                ChannelConstants.Gameplay,
                (ChessboardRequestResultEvent e) =>
                    MainThread.PostIfValid(this, () => _pageSessionId == session, () => ReceiveRequestResult(e)))
            .UnRegisterWhenNodeExitTree(this);

        this.RegisterEvent(
                ChannelConstants.Gameplay,
                (ChessboardRulesChangedEvent e) =>
                    MainThread.PostIfValid(this, () => _pageSessionId == session, () => SetActiveProfileIndicator(e.ProfileId)))
            .UnRegisterWhenNodeExitTree(this);
    }

    private void ReceiveSnapshot(ChessboardSnapshotReadyEvent @event)
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (_pendingSnapshotRequestId is not null &&
            !string.Equals(@event.RequestId, _pendingSnapshotRequestId, StringComparison.Ordinal))
        {
            return;
        }

        _pendingSnapshotRequestId = null;

        // 状态版本防倒退：初始化等待期若已收到更高版本的变化事件，丢弃较旧快照
        if (@event.StateVersion < _lastAppliedVersion)
        {
            return;
        }

        _lastAppliedVersion = @event.StateVersion;
        SetActiveProfileIndicator(@event.ProfileId);

        if (_tileScene is not null)
        {
            Render(@event.View);
            SetProcessInput(true);
        }
    }

    private void ReceiveView(ChessboardChangedEvent @event)
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (@event.StateVersion > 0 && @event.StateVersion < _lastAppliedVersion)
        {
            return;
        }

        if (@event.StateVersion > _lastAppliedVersion)
        {
            _lastAppliedVersion = @event.StateVersion;
        }

        if (@event.PreviousView is null)
        {
            _renderQueue.Clear();
            _queuedDirection = null;
            CancelActiveMove();
        }

        _renderQueue.Enqueue(@event);
        FlushRender();
    }

    private void ReceiveRequestResult(ChessboardRequestResultEvent @event)
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (_pendingMoveRequestId is not null &&
            string.Equals(@event.RequestId, _pendingMoveRequestId, StringComparison.Ordinal))
        {
            _pendingMoveRequestId = null;
            _moveRequestPending = false;
            TrySendQueuedMove();
        }
    }

    private void FlushRender()
    {
        if (_tileScene is null || _activeMove is not null)
        {
            return;
        }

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
