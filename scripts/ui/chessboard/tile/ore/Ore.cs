using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile.ore;

public partial class Ore : Tile, ITile
{
    public override void _Ready()
    {
        base._Ready();
        Self = this;
        __BindNodeSignals_Generated();
    }

    public override void _ExitTree()
    {
        __UnbindNodeSignals_Generated();
        base._ExitTree();
    }
}
