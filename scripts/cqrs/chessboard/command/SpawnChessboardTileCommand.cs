using GFramework.Core.Command;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子生成一块：读盘 → 掷块 → 写回整盘（满盘时不动）。
/// </summary>
/// <remarks>
///     结果只留在 Model 里，调用方通过查询得知新盘。必须是异步命令：Godot 侧禁止同步 CQRS 入口。
/// </remarks>
public sealed class SpawnChessboardTileCommand : AbstractAsyncCommand
{
    protected override async Task OnExecuteAsync()
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var cells = state.Tiles.ToArray();

        if (!this.GetSystem<ChessboardSpawnSystem>()!.TrySpawn(cells, state.Profile.TwoChance))
            return;

        await this.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells }).ConfigureAwait(false);
    }
}
