using Bladesmith2048.scripts.ui.page.test_chessboard_page;

namespace Bladesmith2048.GodotTests;

// 仅跳过页面装配；使用生产 _Input 与真实 Godot GUI 路由。
public partial class ChessboardSwipeTestPage : TestChessboardPage
{
    public override void _Ready()
    {
    }
}
