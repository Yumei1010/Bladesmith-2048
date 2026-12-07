using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.command.result;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.enums.move_outcome;
using Bladesmith2048.scripts.framework.events;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘移动系统：一回合的业务判定与编排，处理完广播 <see cref="ChessboardChangedEvent" />。
/// </summary>
/// <remarks>
///     <para>本系统不引用任何其它系统：读走查询、算走命令（<see cref="MergeChessboardCommand" /> /
///     <see cref="SpawnChessboardTileCommand" /> / <see cref="ConsumeChessboardMoveCommand" />），
///     Model 同时充当各步骤之间交换数据的媒介。</para>
///     <para>时序要求：每个嵌套命令都要 await 完再查询，否则会读到中间态；
///     被顶死时（合并前后盘面一致）不生成、不扣次数、不发事件。</para>
/// </remarks>
public sealed class ChessboardMoveSystem : AbstractSystem
{
    /// <inheritdoc />
    protected override void OnInit()
    {
    }

    /// <summary>
    ///     走一步：判定 → 合并 → 生成 → 扣次数 → 广播变化。
    /// </summary>
    /// <param name="direction">移动方向。</param>
    /// <returns>移动结果；只有 <see cref="MoveOutcome.Moved" /> 会写库并广播。</returns>
    public async Task<MoveOutcome> TryMoveAsync(MoveDirection direction)
    {
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);

        if (!state.Profile.Allows(direction))
            return MoveOutcome.DirectionNotAllowed;

        if (!state.CanMove)
            return MoveOutcome.NoMovesLeft;

        var merge = await this.SendCommandAsync(
            new MergeChessboardCommand(new MoveCommandInput { Direction = direction })).ConfigureAwait(false);
        if (!merge.Moved)
            return MoveOutcome.Blocked;

        await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new ConsumeChessboardMoveCommand()).ConfigureAwait(false);

        var final = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        Publish(state, final, merge);
        return MoveOutcome.Moved;
    }

    /// <summary>广播棋盘变化；单测里手工装配的系统没有架构上下文，此时跳过广播。</summary>
    private void Publish(ChessboardTilesView before, ChessboardTilesView state, ChessboardMergeResult merge)
    {
        if (Context is null)
            return;

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardChangedEvent
        {
            View = ChessboardView.From(state.Tiles, state.Rows, state.Cols, state.Remaining),
            PreviousView = ChessboardView.From(before.Tiles, before.Rows, before.Cols, before.Remaining),
            Movements = merge.Movements
        });
    }
}
