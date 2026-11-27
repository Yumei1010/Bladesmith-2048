using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.chessboard;

/// <summary>
///     棋盘开局系统：开新局与切换规则预设，处理完广播对应事件。
/// </summary>
/// <remarks>
///     与 <see cref="ChessboardMoveSystem" /> 同构：不引用任何系统，读走查询、写走原子命令，
///     Model 充当步骤之间的交换媒介。尺寸变化时重开棋盘并额外广播一次棋盘变化。
/// </remarks>
public sealed class ChessboardStartSystem : AbstractSystem
{
    /// <inheritdoc />
    protected override void OnInit()
    {
    }

    /// <summary>开新局：清盘 → 重置次数 → 掷两块 → 广播棋盘变化。</summary>
    public async Task StartAsync()
    {
        await this.SendCommandAsync(new ResetChessboardCellsCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new ResetChessboardBudgetCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);
        await this.SendCommandAsync(new SpawnChessboardTileCommand()).ConfigureAwait(false);

        PublishChanged(await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false));
    }

    /// <summary>
    ///     切换规则预设：换预设 + 广播规则变化；尺寸变化时重开棋盘。
    /// </summary>
    /// <param name="profileId">目标预设 id。</param>
    /// <returns>是否因为尺寸变化重开了棋盘。</returns>
    /// <exception cref="ArgumentException">预设 id 不存在时抛出。</exception>
    public async Task<bool> ApplyProfileAsync(string profileId)
    {
        var target = ChessboardProfile.Find(profileId);
        var state = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        var resized = target.Rows != state.Rows || target.Cols != state.Cols;

        await this.SendCommandAsync(new ConfigureChessboardCommand { ProfileId = target.Id }).ConfigureAwait(false);

        // 剩余次数以 Model 当前值为准（切预设=重置次数，此刻应等于预设初值）
        var current = await this.SendQueryAsync(new GetChessboardTilesQuery()).ConfigureAwait(false);
        PublishRules(target, current.Remaining);

        if (!resized)
            return false;

        await StartAsync().ConfigureAwait(false);
        return true;
    }

    /// <summary>广播棋盘变化；单测里手工装配的系统没有架构上下文，此时跳过广播。</summary>
    private void PublishChanged(ChessboardTilesView state)
    {
        if (Context is null)
            return;

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardChangedEvent
        {
            View = ChessboardView.From(state.Tiles, state.Rows, state.Cols, state.Remaining)
        });
    }

    /// <summary>广播规则切换；单测里手工装配的系统没有架构上下文，此时跳过广播。</summary>
    private void PublishRules(ChessboardProfile profile, int remaining)
    {
        if (Context is null)
            return;

        this.SendEvent(ChannelConstants.Gameplay, new ChessboardRulesChangedEvent
        {
            ProfileId = profile.Id,
            Remaining = remaining
        });
    }
}
