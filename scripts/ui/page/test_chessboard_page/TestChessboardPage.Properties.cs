using Godot;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.ui.chessboard.tile;

namespace Bladesmith2048.scripts.ui.page.test_chessboard_page;

public partial class TestChessboardPage
{
    private Tile?[] _tiles = [];

    /// <summary>每格的像素坐标（方块左上角），随窗口尺寸重算。</summary>
    private Vector2[] _positions = [];

    private PackedScene? _tileScene;
    private ChessboardChangedEvent? _pending;
    private Vector2? _dragStart;
}
