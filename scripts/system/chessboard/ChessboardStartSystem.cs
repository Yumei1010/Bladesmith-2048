using System.Threading;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.gate;
using GFramework.Core.Abstractions.Environment;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘开局、规则切换与快照交付系统：共用 <see cref="ChessboardOperationGate" />，
///     确保内部步骤无门重入、写前 Memento 自动回滚及门内按序事件发布。
/// </summary>
public sealed class ChessboardStartSystem : AbstractSystem
{
    private ChessboardOperationGate _gate = null!;

    protected override void OnInit()
    {
        _gate = this.GetUtility<ChessboardOperationGate>() ?? new ChessboardOperationGate();
    }

    /// <summary>开新局：清盘 → 重置预算 → 生成两块 → 递增版本 → 门内发变化与结果事件。</summary>
    public Task StartAsync(string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return StartGatedAsync(effectiveRequestId, cancellationToken);
    }

    /// <summary>
    ///     切换规则预设（仅开发环境允许）：显式组合重置预算策略，尺寸变化时复用无门内部开局步骤。
    /// </summary>
    public Task<bool> ApplyProfileAsync(
        string profileId,
        string? requestId = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return ApplyProfileGatedAsync(profileId, effectiveRequestId, cancellationToken);
    }

    /// <summary>在执行门内读取一致棋盘快照，并发布 <see cref="ChessboardSnapshotReadyEvent" />。</summary>
    public Task RequestSnapshotAsync(string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return _gate.ExecuteAsync(
            async _ =>
            {
                var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
                var view = ChessboardView.From(
                    state.Tiles,
                    state.Rows,
                    state.Cols,
                    state.Remaining,
                    state.StateVersion);
                PublishSnapshotReady(effectiveRequestId, state.Profile.Id, view);
                PublishResult(effectiveRequestId, nameof(RequestChessboardSnapshotCommand), OperationOutcome.Applied, null);
            },
            cancellationToken);
    }

    private async Task StartGatedAsync(string requestId, CancellationToken cancellationToken)
    {
        try
        {
            await _gate.ExecuteAsync(
                async _ =>
                {
                    var memento = await this.SendQueryAsync(new CaptureChessboardMementoQuery()).ConfigureAwait(false);
                    try
                    {
                        var final = await ResetBoardAndSpawnInsideGateAsync().ConfigureAwait(false);
                        PublishChanged(final);
                        PublishResult(requestId, nameof(NewGameCommand), OperationOutcome.Applied, null);
                    }
                    catch
                    {
                        await this.SendCommandAsync(new RestoreChessboardMementoCommand { Memento = memento })
                            .ConfigureAwait(false);
                        PublishResult(requestId, nameof(NewGameCommand), OperationOutcome.Failed, "InternalError");
                        throw;
                    }
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            PublishResult(requestId, nameof(NewGameCommand), OperationOutcome.Canceled, "Canceled");
            throw;
        }
    }

    private async Task<bool> ApplyProfileGatedAsync(
        string profileId,
        string requestId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _gate.ExecuteAsync(
                _ => ExecuteApplyProfileInsideGateAsync(profileId, requestId),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            PublishResult(requestId, nameof(SetChessboardRulesCommand), OperationOutcome.Canceled, "Canceled");
            throw;
        }
    }

    private async Task<bool> ExecuteApplyProfileInsideGateAsync(string profileId, string requestId)
    {
        var environment = this.GetService<IEnvironment>();
        if (!string.Equals(environment?.Name, GameConstants.Development, StringComparison.Ordinal))
        {
            PublishResult(
                requestId,
                nameof(SetChessboardRulesCommand),
                OperationOutcome.Rejected,
                "EnvironmentNotAllowed");
            return false;
        }

        // 先校验目标预设合法性，非法直接抛出且零写入
        var target = ChessboardProfile.Find(profileId);
        var before = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var resized = target.Rows != before.Rows || target.Cols != before.Cols;
        var memento = await this.SendQueryAsync(new CaptureChessboardMementoQuery()).ConfigureAwait(false);

        try
        {
            await this.SendCommandAsync(new ConfigureChessboardCommand { ProfileId = target.Id }).ConfigureAwait(false);
            // 业务策略显性化：切换规则时重置剩余次数
            await this.SendCommandAsync(new ResetChessboardBudgetCommand()).ConfigureAwait(false);

            ChessboardTilesView final;
            if (resized)
            {
                final = await ResetBoardAndSpawnInsideGateAsync().ConfigureAwait(false);
            }
            else
            {
                await this.SendCommandAsync(new AdvanceChessboardVersionCommand()).ConfigureAwait(false);
                final = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
            }

            PublishRules(target, final.Remaining, final.StateVersion);
            if (resized)
            {
                PublishChanged(final);
            }

            PublishResult(requestId, nameof(SetChessboardRulesCommand), OperationOutcome.Applied, null);
            return resized;
        }
        catch
        {
            await this.SendCommandAsync(new RestoreChessboardMementoCommand { Memento = memento }).ConfigureAwait(false);
            PublishResult(requestId, nameof(SetChessboardRulesCommand), OperationOutcome.Failed, "InternalError");
            throw;
        }
    }

    /// <summary>无门内部开局编排：供顶层开局与尺寸变化切规则复用，避免重入执行门。</summary>
    private async Task<ChessboardTilesView> ResetBoardAndSpawnInsideGateAsync()
    {
        await this.SendCommandAsync(new ResetChessboardCellsCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new ResetChessboardBudgetCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new AdvanceChessboardVersionCommand()).ConfigureAwait(false);
        return await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
    }

    private void PublishChanged(ChessboardTilesView state)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardChangedEvent
        {
            View = ChessboardView.From(state.Tiles, state.Rows, state.Cols, state.Remaining, state.StateVersion)
        });
    }

    private void PublishRules(ChessboardProfile profile, int remaining, long stateVersion)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardRulesChangedEvent
        {
            ProfileId = profile.Id,
            Remaining = remaining,
            StateVersion = stateVersion
        });
    }

    private void PublishSnapshotReady(string requestId, string profileId, ChessboardView view)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardSnapshotReadyEvent
        {
            RequestId = requestId,
            StateVersion = view.StateVersion,
            View = view,
            ProfileId = profileId
        });
    }

    private void PublishResult(string requestId, string operation, OperationOutcome outcome, string? reason)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardRequestResultEvent
        {
            RequestId = requestId,
            Operation = operation,
            Outcome = outcome,
            Reason = reason
        });
    }

    private static string ResolveRequestId(string? requestId) =>
        !string.IsNullOrWhiteSpace(requestId)
            ? requestId
            : ExecutionTraceScope.CurrentRequestId ?? ExecutionTraceScope.NewRequestId();
}
