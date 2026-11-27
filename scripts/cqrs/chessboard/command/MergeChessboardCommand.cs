using GFramework.Core.Command;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.system.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子合并一次：读盘 → 取线表 → 合并 → 有变化才写回整盘。
/// </summary>
/// <remarks>
///     合并结果只留在 Model 里，调用方（系统）通过再次查询得知有没有变化，
///     因此本命令不返回值、不发事件。必须是异步命令：Godot 侧禁止同步 CQRS 入口。
/// </remarks>
public sealed class MergeChessboardCommand : AbstractAsyncCommand
{
    /// <summary>合并方向。</summary>
    public required MoveDirection Direction { get; set; }

    protected override async Task OnExecuteAsync()
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var cells = state.Tiles.ToArray();

        var lines = this.GetSystem<ChessboardGeometrySystem>()!
            .Lines(state.Rows, state.Cols, Direction);

        if (!this.GetSystem<ChessboardMergeSystem>()!.Move(cells, lines))
            return;

        await this.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells }).ConfigureAwait(false);
    }
}
