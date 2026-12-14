using Bladesmith2048.scripts.ui.chessboard.tile;
using Godot;

namespace Bladesmith2048.GodotTests;

internal static class TileTestResources
{
    public static AnimationPlayer AddTile(Node parent, Tile tile)
    {
        tile.Position = new Vector2(100, 100);
        tile.Size = new Vector2(128, 128);
        // 判向用例固定命中矩形，场景可独立选择是否让形变影响命中。
        tile.OffsetTransformVisualOnly = true;
        var player = CreateAnimationPlayer();
        tile.AddChild(player);
        parent.AddChild(tile);
        return player;
    }

    public static AnimationPlayer CreateAnimationPlayer()
    {
        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        var library = new AnimationLibrary();
        var repository = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "../.."));
        foreach (var (folder, name) in new[]
                 { ("hover", "tile_hover_h"), ("hover", "tile_hover_v"), ("generate", "tile_generate") })
        {
            var path = Path.Combine(repository, "resource/animation/tile", folder, name + "_animation.res");
            var animation = ResourceLoader.Load<Animation>(path.Replace('\\', '/'))
                ?? throw new InvalidOperationException($"Failed to load tile animation: {path}");
            library.AddAnimation(name, animation);
        }

        player.AddAnimationLibrary("", library);
        return player;
    }
}
