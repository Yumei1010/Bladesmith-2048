using System.Collections.Immutable;
using System.IO;
using Bladesmith2048.scripts.data.chessboard;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.framework.config;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.Tests;

/// <summary>
///     棋盘测试助手：摆盘、读盘、以及调用纯领域算法的便捷包装。
/// </summary>
/// <remarks>
///     配方表一律从 resource 真实配置加载，与运行时一致。
/// </remarks>
internal static class Boards
{
    /// <summary>按经典 4×4 摆盘（行优先，0 表示留空）。</summary>
    public static ChessboardModel Create(params int[] tiers) => CreateSized(4, 4, tiers);

    /// <summary>按指定行列摆盘（矩形盘用例用）。</summary>
    public static ChessboardModel CreateSized(int rows, int cols, params int[] tiers)
    {
        var model = new ChessboardModel();
        model.Configure(ChessboardProfile.Classic4Endless with { Rows = rows, Cols = cols });
        model.ResetCells();
        model.ResetBudget();

        Assert.Equal(model.CellCount, tiers.Length);
        for (var index = 0; index < tiers.Length; index++)
            if (tiers[index] != 0)
                model.SetCell(index, new ChessboardTile(tiers[index]));

        return model;
    }

    /// <summary>整盘块（副本），供纯领域算法/命令直接计算。</summary>
    public static ChessboardTile[] Tiles(ChessboardModel model) => model.Cells.ToArray();

    /// <summary>按方向取不可变线表。</summary>
    public static ImmutableArray<ImmutableArray<int>> Lines(ChessboardModel model, MoveDirection direction) =>
        ChessboardGeometry.Lines(model.Rows, model.Cols, direction);

    /// <summary>使用纯领域生成算法在工作缓冲中掷入一块（配方默认走真实配置）。</summary>
    public static ChessboardSpawnResult TrySpawn(
        Span<ChessboardTile> cells,
        double twoChance,
        Random? random = null,
        TileRecipeCatalog? catalog = null) =>
        ChessboardTileSpawner.TrySpawn(cells, twoChance, random ?? new Random(), catalog ?? CreateRecipeCatalog());

    /// <summary>从 resource 真实配置构建配方目录（与生产一致）。</summary>
    public static TileRecipeCatalog CreateRecipeCatalog() => new(LoadTileRegistry());

    /// <summary>读指定行列的等级。</summary>
    public static int Cell(ChessboardModel model, int row, int col) => model[model.Index(row, col)].Tier;

    /// <summary>读整行等级。</summary>
    public static int[] Row(ChessboardModel model, int row) =>
        model.Cells.Slice(row * model.Cols, model.Cols).ToArray().Select(static tile => tile.Tier).ToArray();

    /// <summary>读整行块（含隐藏属性）。</summary>
    public static ChessboardTile[] RowTiles(ChessboardModel model, int row) =>
        model.Cells.Slice(row * model.Cols, model.Cols).ToArray();

    /// <summary>棋盘上非空格数量。</summary>
    public static int FilledCount(ChessboardModel model) =>
        model.Cells.ToArray().Count(static tile => !tile.IsEmpty);

    /// <summary>从整盘块读指定行列的等级。</summary>
    public static int Cell(ChessboardTile[] cells, int cols, int row, int col) => cells[row * cols + col].Tier;

    private static ConfigRegistry LoadTileRegistry()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is { Parent: not null })
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "resource", "schemas")))
            {
                var registry = new ConfigRegistry();
                var loader = new YamlConfigLoader(Path.Combine(dir.FullName, "resource"))
                    .RegisterTable<string, ChessboardTileConfig>(
                        ChessboardTileConfigBindings.Metadata.TableName,
                        ChessboardTileConfigBindings.Metadata.ConfigRelativePath,
                        ChessboardTileConfigBindings.Metadata.SchemaRelativePath,
                        static config => config.Id,
                        StringComparer.Ordinal);
                loader.LoadAsync(registry).GetAwaiter().GetResult();
                return registry;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("resource/schemas 目录未找到（仓库根）");
    }
}

