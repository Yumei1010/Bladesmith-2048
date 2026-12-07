using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

public partial class Tile
{
    private Button Self = null!;

    [GetNode("AnimationPlayer")]
    private AnimationPlayer AnimationPlayer = null!;
}
