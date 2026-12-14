using System.Threading;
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
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.gate;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘移动系统：在 <see cref="ChessboardOperationGate" /> 内完成准入判定、写前 Memento 备份、
///     合并、生成、扣次数、版本递增与门内按序事件发布；中途异常自动原子回滚。
/// </summary>
public sealed class ChessboardMoveSystem : AbstractSystem
{
    private ChessboardOperationGate _gate = null!;

    protected override void OnInit()
    {
        _gate = this.GetUtility<ChessboardOperationGate>() ?? new ChessboardOperationGate();
    }

    /// <summary>
    ///     走一步：串行进门 → 判定 → 备份 → 合并 → 生成 → 扣次数 → 递增版本 → 广播事件。
    /// </summary>
    public Task<MoveOutcome> TryMoveAsync(
        MoveDirection direction,
        string? requestId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return TryMoveGatedAsync(direction, effectiveRequestId, cancellationToken);
    }

    private async Task<MoveOutcome> TryMoveGatedAsync(
        MoveDirection direction,
        string requestId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _gate.ExecuteAsync(
                _ => ExecuteMoveInsideGateAsync(direction, requestId),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            PublishResult(requestId, OperationOutcome.Canceled, "Canceled");
            throw;
        }
    }

    private async Task<MoveOutcome> ExecuteMoveInsideGateAsync(MoveDirection direction, string requestId)
    {
        var before = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);

        if (!before.Profile.Allows(direction))
        {
            PublishResult(requestId, OperationOutcome.Rejected, "DirectionNotAllowed");
            return MoveOutcome.DirectionNotAllowed;
        }

        if (!before.CanMove)
        {
            PublishResult(requestId, OperationOutcome.Rejected, "NoMovesLeft");
            return MoveOutcome.NoMovesLeft;
        }

        var memento = await this.SendQueryAsync(new CaptureChessboardMementoQuery()).ConfigureAwait(false);
        try
        {
            var merge = await this.SendCommandAsync(
                new MergeChessboardCommand(new MoveChessboardCommandInput { Direction = direction })).ConfigureAwait(false);
            if (!merge.Moved)
            {
                PublishResult(requestId, OperationOutcome.NoChange, "Blocked");
                return MoveOutcome.Blocked;
            }

            await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);
            await this.SendCommandAsync(new ConsumeChessboardMoveCommand()).ConfigureAwait(false);
            await this.SendCommandAsync(new AdvanceChessboardVersionCommand()).ConfigureAwait(false);

            var final = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
            PublishChanged(before, final, merge);
            PublishResult(requestId, OperationOutcome.Applied, null);
            return MoveOutcome.Moved;
        }
        catch
        {
            await this.SendCommandAsync(new RestoreChessboardMementoCommand { Memento = memento }).ConfigureAwait(false);
            PublishResult(requestId, OperationOutcome.Failed, "InternalError");
            throw;
        }
    }

    private void PublishChanged(ChessboardTilesView before, ChessboardTilesView state, ChessboardMergeResult merge)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardChangedEvent
        {
            View = ChessboardView.From(state.Tiles, state.Rows, state.Cols, state.Remaining, state.StateVersion),
            PreviousView = ChessboardView.From(
                before.Tiles,
                before.Rows,
                before.Cols,
                before.Remaining,
                before.StateVersion),
            Movements = merge.Movements
        });
    }

    private void PublishResult(string requestId, OperationOutcome outcome, string? reason)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardRequestResultEvent
        {
            RequestId = requestId,
            Operation = nameof(MoveChessboardCommand),
            Outcome = outcome,
            Reason = reason
        });
    }

    private static string ResolveRequestId(string? requestId) =>
        !string.IsNullOrWhiteSpace(requestId)
            ? requestId
            : ExecutionTraceScope.CurrentRequestId ?? ExecutionTraceScope.NewRequestId();
}
