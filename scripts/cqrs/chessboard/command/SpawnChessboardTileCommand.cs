using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.random;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     可组合生成操作：读盘 → 经纯领域算法掷出新块 → 单格原子写入，并在 Trace 记录确切生成位置与等级以便复现。
/// </summary>
public sealed class SpawnChessboardTileCommand()
    : AbstractAsyncCommand<EmptyCommandInput, ChessboardSpawnResult>(new EmptyCommandInput()), ITraceSummaryProvider
{
    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result)
    {
        if (result is not ChessboardSpawnResult spawn)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["spawned"] = spawn.Spawned,
            ["cellIndex"] = spawn.CellIndex,
            ["tier"] = spawn.Tile.Tier
        };
    }

    protected override async Task<ChessboardSpawnResult> OnExecuteAsync(EmptyCommandInput input)
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var random = this.GetUtility<GameRandom>()!.Random;
        var recipes = this.GetUtility<TileRecipeCatalog>()!;

        var spawn = ChessboardTileSpawner.TryRoll(state.Tiles, state.Profile.TwoChance, random, recipes);
        if (!spawn.Spawned)
        {
            return spawn;
        }

        await this.SendCommandAsync(new SetChessboardCellCommand
        {
            CellIndex = spawn.CellIndex,
            Tile = spawn.Tile
        }).ConfigureAwait(false);

        return spawn;
    }
}
