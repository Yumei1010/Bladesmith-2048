using Godot;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.ui.chessboard.tile;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    private Tile?[] _tiles = [];

    /// <summary>每格的像素坐标（方块左上角），随窗口尺寸重算。</summary>
    private Vector2[] _positions = [];

    private PackedScene? _tileScene;
    private readonly Queue<ChessboardChangedEvent> _renderQueue = new();
    private readonly List<Tile> _mergingTiles = [];
    private ChessboardView? _displayedView;
    private ChessboardChangedEvent? _activeMove;
    private int _presentationGeneration;
    private int _pageSessionId;
    private long _lastAppliedVersion = -1;
    private string? _pendingSnapshotRequestId;
    private string? _pendingMoveRequestId;
    private bool _moveRequestPending;
    private MoveDirection? _queuedDirection;
    private Vector2? _dragStart;
}
