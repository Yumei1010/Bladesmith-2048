using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.Tests;

/// <summary>
///     生成系统测试：空格采样、2/4 概率与满盘拒绝。
/// </summary>
/// <remarks>系统不碰模型，直接对整盘块操作；概率用 0 / 1 端点保证确定性。</remarks>
public class ChessboardSpawnSystemTests
{
    [Fact]
    public void TrySpawn_FillsExactlyOneEmptyCell()
    {
        var cells = new ChessboardTile[16];
        var spawn = Boards.SpawnSystem();

        var spawned = spawn.TrySpawn(cells, 0.9);

        Assert.True(spawned);
        Assert.Equal(1, cells.Count(static tile => !tile.IsEmpty));
    }

    [Fact]
    public void TrySpawn_AlwaysFour_WhenTwoChanceIsZero()
    {
        var spawn = Boards.SpawnSystem();
        var cells = new ChessboardTile[16];

        for (var attempt = 0; attempt < 32; attempt++)
        {
            Array.Clear(cells);
            spawn.TrySpawn(cells, 0.0);

            Assert.Contains(cells, static tile => tile.Tier == 4);
            Assert.DoesNotContain(cells, static tile => tile.Tier == 2);
        }
    }

    [Fact]
    public void TrySpawn_AlwaysTwo_WhenTwoChanceIsOne()
    {
        var spawn = Boards.SpawnSystem();
        var cells = new ChessboardTile[16];

        for (var attempt = 0; attempt < 32; attempt++)
        {
            Array.Clear(cells);
            spawn.TrySpawn(cells, 1.0);

            Assert.Contains(cells, static tile => tile.Tier == 2);
            Assert.DoesNotContain(cells, static tile => tile.Tier == 4);
        }
    }

    [Fact]
    public void TrySpawn_FillsOreComposition()
    {
        var cells = new ChessboardTile[16];
        var spawn = Boards.SpawnSystem();

        spawn.TrySpawn(cells, 0.9);

        var tile = Assert.Single(cells, static tile => !tile.IsEmpty);
        Assert.Equal(10, tile[Bladesmith2048.scripts.enums.element.Elements.Fe]);
        Assert.InRange(tile.Total, 15, 19);
    }

    [Fact]
    public void TrySpawn_ReturnsFalseOnFullBoard()
    {
        var cells = new ChessboardTile[16];
        for (var index = 0; index < cells.Length; index++)
            cells[index] = new ChessboardTile(2);

        var spawn = Boards.SpawnSystem();

        Assert.False(spawn.TrySpawn(cells, 0.9));
    }
}
