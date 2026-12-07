using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.global;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.ui.chessboard.grid;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    [GetNode] private Grid Board = null!;

    /// <summary>方块层：方块不挂在格子里，而是这层上按像素定位，窗口缩放时也能贴回格子。</summary>
    [GetNode] private Control TileLayer = null!;

    /// <summary>架构就绪后取首帧快照；事件只覆盖进场之后的变化。</summary>
    private async Task ReadyAsync()
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();

            // 交回主线程再碰节点（await 之后可能已在池线程）
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var view = await this.SendQueryAsync(new GetChessboardQuery());

            // 异步查询的续体可能不在主线程，再等一帧把执行权交回主线程
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            _tileScene = GD.Load<PackedScene>(TileScenePath);
            LayoutPositions();
            // 初始化期间只展示最新快照，不补播进场之前的回合。
            while (_renderQueue.TryDequeue(out var pending))
                view = pending.View;
            Render(view);
            SetProcessInput(true);
            _log.Debug("Test chessboard page ready");
        }
        catch (Exception ex)
        {
            _log.Error("Test chessboard page initialize failed", ex);
        }
    }
}
