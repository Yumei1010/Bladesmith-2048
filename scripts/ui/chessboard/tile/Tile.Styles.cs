using Godot;

namespace Bladesmith2048.scripts.ui.chessboard.tile;

partial class Tile
{
    private static Color ColorFor(int value) => value switch
    {
        2 => Color.FromHtml("3b4a5a"),
        4 => Color.FromHtml("43607a"),
        8 => Color.FromHtml("c98a5b"),
        16 => Color.FromHtml("c9744a"),
        32 => Color.FromHtml("c95c4a"),
        64 => Color.FromHtml("c9423b"),
        128 => Color.FromHtml("d4ae43"),
        256 => Color.FromHtml("d49a3a"),
        512 => Color.FromHtml("d48231"),
        1024 => Color.FromHtml("7c9f5a"),
        2048 => Color.FromHtml("5a9f7f"),
        _ => Color.FromHtml("8f5bd4")
    };

    private static Color TextColorFor(int value) =>
        value is >= 128 and < 1024 ? Color.FromHtml("2a2f36") : Color.FromHtml("f2f5f8");
}
