using GFramework.Core.Abstractions.Controller;
using GFramework.Game.Abstractions.Enums;
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.SourceGenerators.Abstractions.UI;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.enums.ui;
using Bladesmith2048.scripts.ui.chessboard.tile;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

/// <summary>
///     2048 棋盘页面：把输入桥接为入口命令，完全通过事件驱动渲染与等待解除。
/// </summary>
[Log]
[ContextAware]
[AutoUiPage(nameof(UiKey.Chessboard), nameof(UiLayer.Page))]
public partial class TestChessboardPage : Control, IController, IUiPageBehaviorProvider, ISimpleUiPage
{
    /// <summary>拖拽超过这个距离（像素）才算一次滑动，避免误触。</summary>
    private const float SwipeThreshold = 48f;

    /// <summary>方块模板场景。</summary>
    private const string TileScenePath = "res://scenes/ui/chessboard/tile/tile.tscn";

    public override void _Ready()
    {
        __InjectGetNodes_Generated();

        // 进场顺序：递增页面会话 → 屏蔽输入 → 绑定局部控件 → 先建事件订阅 → 异步就绪并请求快照
        var session = ++_pageSessionId;
        SetProcessInput(false);

        // 窗口尺寸变了要把格子坐标重算一遍，否则方块会错位
        Resized += OnResized;
        SyncBlueprintBackground();
        BindBlueprintToolbar();

        RegisterEvents(session);

        _ = ReadyAsync(session);
    }

    public override void _ExitTree()
    {
        _pageSessionId++;
        _pendingSnapshotRequestId = null;
        _pendingMoveRequestId = null;
        _moveRequestPending = false;
        UnbindBlueprintToolbar();
        if (IsConnected(SignalName.Resized, Callable.From(OnResized)))
        {
            Resized -= OnResized;
        }

        _renderQueue.Clear();
        _queuedDirection = null;
        CancelActiveMove();
    }

    /// <summary>格子像素坐标：直接问 Grid 的格子节点，不写死布局数字。</summary>
    private void LayoutPositions()
    {
        var cells = Board.Cells;
        if (_positions.Length != cells.Length)
            _positions = new Vector2[cells.Length];

        for (var index = 0; index < cells.Length; index++)
            _positions[index] = cells[index].GlobalPosition - TileLayer.GlobalPosition;
    }

    /// <summary>窗口变化时重算坐标，并把现有方块贴回格子。</summary>
    private void OnResized()
    {
        SyncBlueprintBackground();
        LayoutPositions();
        if (_activeMove is not null)
        {
            FinishMove();
            return;
        }

        for (var index = 0; index < _tiles.Length; index++)
            if (_tiles[index] is { } tile)
            {
                tile.StopSlide();
                tile.Position = _positions[index];
                tile.Size = Board.Cells[index].Size;
            }
    }

    /// <summary>按视图重建方块。</summary>
    private void Render(ChessboardView view)
    {
        CancelActiveMove();
        foreach (var tile in _tiles)
            RetireTile(tile);

        // 场景里的格子节点数是固定的：尺寸一变就得先做动态网格，否则宁可报错也不越界
        if (Board.Cells.Length != view.CellCount)
        {
            _tiles = [];
            _displayedView = null;
            _log.Error($"Board cell count {Board.Cells.Length} does not match view {view.Rows}x{view.Cols}; rendering skipped.");
            return;
        }

        _tiles = new Tile?[view.CellCount];
        _displayedView = view;

        for (var index = 0; index < view.CellCount; index++)
        {
            var value = view.Cells[index];
            if (value > 0)
                CreateTile(index, value);
        }

        UpdateBlueprintHud(view);
    }

    private void CreateTile(int index, int value)
    {
        var tile = _tileScene!.Instantiate<Tile>();
        tile.Size = Board.Cells[index].Size;
        tile.Position = _positions[index];
        TileLayer.AddChild(tile);
        tile.SetValue(value);

        _tiles[index] = tile;
        tile.PlayGenerateAnimation();
    }

    private static void RetireTile(Tile? tile)
    {
        if (tile is null || !IsInstanceValid(tile))
            return;

        tile.Hide();
        tile.QueueFree();
    }
}
