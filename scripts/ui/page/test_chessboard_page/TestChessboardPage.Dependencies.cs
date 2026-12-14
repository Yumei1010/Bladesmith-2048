using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.global;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.framework.command;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.ui.chessboard.grid;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    [GetNode] private Grid Board = null!;

    /// <summary>方块层：方块不挂在格子里，而是这层上按像素定位，窗口缩放时也能贴回格子。</summary>
    [GetNode] private Control TileLayer = null!;

    /// <summary>
    ///     等架构与展示资源就绪后发送首次快照请求命令；不再直接发业务 Query 刷新界面。
    /// </summary>
    private async Task ReadyAsync(int session)
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();

            // 交回主线程再碰节点（await 之后可能已在池线程）
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsSessionActive(session))
            {
                return;
            }

            _tileScene = GD.Load<PackedScene>(TileScenePath);
            LayoutPositions();

            if (_renderQueue.Count > 0)
            {
                FlushLatestBeforeReady();
            }

            var requestId = ExecutionTraceScope.NewRequestId();
            _pendingSnapshotRequestId = requestId;
            this.SendCommandDetached(new RequestChessboardSnapshotCommand(requestId), _log);
            _log.Debug("Test chessboard page requested initial snapshot.");
        }
        catch (Exception ex)
        {
            // 关键业务页初始化失败：记录 Error 并确保输入保持屏蔽，不放任受损页面继续响应
            SetProcessInput(false);
            _log.Error("Test chessboard page initialization failed; input disabled.", ex);
        }
    }

    private bool IsSessionActive(int session) =>
        GodotObject.IsInstanceValid(this) && IsInsideTree() && _pageSessionId == session;

    private void FlushLatestBeforeReady()
    {
        ChessboardChangedEvent? latest = null;
        while (_renderQueue.TryDequeue(out var pending))
        {
            latest = pending;
        }

        if (latest is not null)
        {
            _lastAppliedVersion = Math.Max(_lastAppliedVersion, latest.View.StateVersion);
            Render(latest.View);
            SetProcessInput(true);
        }
    }
}
