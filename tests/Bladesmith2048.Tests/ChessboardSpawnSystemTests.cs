using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     生成纯领域算法测试：空格采样、2/4 概率、只读推演与满盘拒绝。
/// </summary>
public class ChessboardSpawnSystemTests
{
    [Fact]
    public void TrySpawn_FillsExactlyOneEmptyCell()
    {
        var cells = new ChessboardTile[16];

        var result = Boards.TrySpawn(cells, 0.9);

        Assert.True(result.Spawned);
        Assert.InRange(result.CellIndex, 0, 15);
        Assert.Equal(result.Tile, cells[result.CellIndex]);
        Assert.Equal(1, cells.Count(static tile => !tile.IsEmpty));
    }

    [Fact]
    public void TryRoll_DoesNotMutateInputBuffer()
    {
        var cells = new ChessboardTile[16];
        var catalog = Boards.CreateRecipeCatalog();

        var result = ChessboardTileSpawner.TryRoll(cells, 1.0, new Random(7), catalog);

        Assert.True(result.Spawned);
        Assert.Equal(2, result.Tile.Tier);
        Assert.All(cells, static tile => Assert.True(tile.IsEmpty));
    }

    [Fact]
    public void TrySpawn_AlwaysFour_WhenTwoChanceIsZero()
    {
        var catalog = Boards.CreateRecipeCatalog();
        var random = new Random(17);
        var cells = new ChessboardTile[16];

        for (var attempt = 0; attempt < 32; attempt++)
        {
            Array.Clear(cells);
            Boards.TrySpawn(cells, 0.0, random, catalog);

            Assert.Contains(cells, static tile => tile.Tier == 4);
            Assert.DoesNotContain(cells, static tile => tile.Tier == 2);
        }
    }

    [Fact]
    public void TrySpawn_AlwaysTwo_WhenTwoChanceIsOne()
    {
        var catalog = Boards.CreateRecipeCatalog();
        var random = new Random(29);
        var cells = new ChessboardTile[16];

        for (var attempt = 0; attempt < 32; attempt++)
        {
            Array.Clear(cells);
            Boards.TrySpawn(cells, 1.0, random, catalog);

            Assert.Contains(cells, static tile => tile.Tier == 2);
            Assert.DoesNotContain(cells, static tile => tile.Tier == 4);
        }
    }

    [Fact]
    public void TrySpawn_FillsOreComposition()
    {
        var cells = new ChessboardTile[16];

        Boards.TrySpawn(cells, 0.9);

        var tile = Assert.Single(cells, static tile => !tile.IsEmpty);
        Assert.Equal(10, tile[Elements.Fe]);
        Assert.InRange(tile.Total, 15, 19);
    }

    [Fact]
    public void TrySpawn_ReturnsFalseOnFullBoard()
    {
        var cells = new ChessboardTile[16];
        for (var index = 0; index < cells.Length; index++)
            cells[index] = new ChessboardTile(2);

        var result = Boards.TrySpawn(cells, 0.9);

        Assert.False(result.Spawned);
        Assert.Equal(-1, result.CellIndex);
        Assert.True(result.Tile.IsEmpty);
    }
}
