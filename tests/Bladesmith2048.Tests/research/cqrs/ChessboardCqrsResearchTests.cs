#pragma warning disable MA0048 // 研究夹具：一个文件承载棋盘实验的辅助类型
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.cqrs.chessboard.query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Command;
using GFramework.Core.Extensions;

namespace Bladesmith2048.Tests.research.cqrs;

/// <summary>
///     研究用复合命令：在两次真实原子写之间插入屏障，让测试能精确观察中间态。
///     它只做编排，写入仍走生产的 <see cref="SetChessboardCellsCommand" /> /
///     <see cref="ConsumeChessboardMoveCommand" />。
/// </summary>
internal sealed class SplitChessboardWriteCommand : AbstractAsyncCommand
{
    public required ChessboardTile[] Cells { get; init; }

    public required RendezvousGate BeforeWrite { get; init; }

    public required RendezvousGate AfterCells { get; init; }

    protected override async Task OnExecuteAsync()
    {
        BeforeWrite.Arrive();
        await BeforeWrite.WaitForReleaseAsync().ConfigureAwait(false);

        await this.SendCommandAsync(new SetChessboardCellsCommand { Cells = Cells }).ConfigureAwait(false);

        AfterCells.Arrive();
        await AfterCells.WaitForReleaseAsync().ConfigureAwait(false);

        await this.SendCommandAsync(new ConsumeChessboardMoveCommand()).ConfigureAwait(false);
    }
}

/// <summary>收集 Gameplay 频段上的真实棋盘变化事件。</summary>
internal sealed class ChessboardEventRecorder : IDisposable
{
    private readonly List<ChessboardChangedEvent> _events = [];
    private readonly IUnRegister _registration;
    private readonly Action<ChessboardChangedEvent>? _onEvent;

    public ChessboardEventRecorder(ChannelEventBus bus, Action<ChessboardChangedEvent>? onEvent = null)
    {
        _onEvent = onEvent;
        _registration = bus.RegisterOnChannel<ChessboardChangedEvent>(
            ChannelConstants.Gameplay,
            eventData =>
            {
                lock (_events)
                    _events.Add(eventData);

                onEvent?.Invoke(eventData);
            });
    }

    public IReadOnlyList<ChessboardChangedEvent> Events
    {
        get
        {
            lock (_events)
                return _events.ToArray();
        }
    }

    public void Clear()
    {
        lock (_events)
            _events.Clear();
    }

    public void Dispose() => _registration.UnRegister();
}

/// <summary>
///     真实棋盘最小装配 + 真实 NewGame/Move 命令的研究测试。
/// </summary>
/// <remarks>
///     历史研究用例（保留回归）：验证 Core 进程内棋盘读写时序与非门控拆分写入的中间态观测。
///     现行棋盘生产契约（执行门串行、StateVersion 单调、Memento 故障回滚、快照与结果事件）详见 <c>ChessboardClosedLoopTests</c>。
///     结论边界：不装 Godot / GameArchitecture / UI，因此不覆盖主线程保护、节点生命周期或原生 UI。
/// </remarks>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class ChessboardCqrsResearchTests
{
    [Fact]
    public async Task NewGameCommand_PersistsBeforeEvent_AndQueryMatchesEventView()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard();
        var model = fixture.Context.GetModel<ChessboardModel>()!;
        int[]? modelTiersAtEvent = null;

        using var recorder = new ChessboardEventRecorder(
            fixture.EventBus,
            _ => modelTiersAtEvent = model.Cells.ToArray().Select(static tile => tile.Tier).ToArray());

        await fixture.Context.SendCommandAsync(new NewGameCommand());

        var view = await fixture.Context.SendQueryAsync(new GetChessboardQuery());

        Assert.Single(recorder.Events);
        Assert.Equal(2, view.Cells.Count(static tier => tier != 0));
        Assert.Equal(2, modelTiersAtEvent!.Count(static tier => tier != 0));
        Assert.Equal<int>(view.Cells, recorder.Events[0].View.Cells);
        Assert.Equal<int>(modelTiersAtEvent, recorder.Events[0].View.Cells);
        Assert.Equal(view.Remaining, recorder.Events[0].View.Remaining);
        Assert.Null(recorder.Events[0].PreviousView);
        Assert.Empty(recorder.Events[0].Movements);
    }

    [Fact]
    public async Task MoveCommand_WritesThenRaisesEvent_AndConsumesOneMove()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard();
        var cells = new ChessboardTile[16];
        cells[0] = new ChessboardTile(2);
        cells[1] = new ChessboardTile(2);

        await SetupDeterministicBoardAsync(fixture, cells);

        var model = fixture.Context.GetModel<ChessboardModel>()!;
        int[]? modelTiersAtEvent = null;
        using var recorder = new ChessboardEventRecorder(
            fixture.EventBus,
            _ => modelTiersAtEvent = model.Cells.ToArray().Select(static tile => tile.Tier).ToArray());

        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Left }));

        var view = await fixture.Context.SendQueryAsync(new GetChessboardQuery());

        Assert.Single(recorder.Events);
        Assert.Equal(99, view.Remaining);
        Assert.Equal(4, view.Cells[0]);
        Assert.Equal(2, view.Cells.Count(static tier => tier != 0));
        Assert.Equal<int>(view.Cells, recorder.Events[0].View.Cells);
        Assert.Equal<int>(modelTiersAtEvent, recorder.Events[0].View.Cells);
        Assert.Equal(view.Remaining, recorder.Events[0].View.Remaining);
        Assert.Equal<int>(cells.Select(static tile => tile.Tier), recorder.Events[0].PreviousView!.Cells);
        Assert.Equal(new[]
        {
            new ChessboardTileMovement(0, 0, false),
            new ChessboardTileMovement(1, 0, true)
        }, recorder.Events[0].Movements);
    }

    [Fact]
    public async Task BlockedMove_DoesNotConsumeMove_AndRaisesNoEvent()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard();
        var cells = new ChessboardTile[16];
        cells[0] = new ChessboardTile(2);

        await SetupDeterministicBoardAsync(fixture, cells);

        using var recorder = new ChessboardEventRecorder(fixture.EventBus);

        var before = await fixture.Context.SendQueryAsync(new GetChessboardQuery());
        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Left }));
        var after = await fixture.Context.SendQueryAsync(new GetChessboardQuery());

        Assert.Equal(100, after.Remaining);
        Assert.Equal<int>(before.Cells, after.Cells);
        Assert.Empty(recorder.Events);
    }

    [Fact]
    public async Task PausedWrite_QuerySeesIntermediateState_IndependentQueriesCanCrossVersions()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard();

        var oldCells = new ChessboardTile[16];
        oldCells[0] = new ChessboardTile(2);

        await fixture.Context.SendCommandAsync(
            new ConfigureChessboardCommand { ProfileId = ChessboardProfile.Classic4Limited100.Id });
        await fixture.Context.SendCommandAsync(new ResetChessboardBudgetCommand());
        await fixture.Context.SendCommandAsync(new SetChessboardCellsCommand { Cells = oldCells });

        var newCells = new ChessboardTile[16];
        newCells[0] = new ChessboardTile(4);
        newCells[1] = new ChessboardTile(2);

        var oldTiers = oldCells.Select(static tile => tile.Tier).ToArray();
        var newTiers = newCells.Select(static tile => tile.Tier).ToArray();

        var (first, snapshot, second) = await RunPausedWriteAsync(fixture, newCells);

        Assert.Equal(100, first.Remaining);
        Assert.Equal(oldTiers, first.Tiles.Select(static tile => tile.Tier).ToArray());
        Assert.Equal(newTiers, snapshot.Cells);
        Assert.Equal(100, snapshot.Remaining);
        Assert.Equal(99, second.Remaining);
        Assert.Equal(newTiers, second.Tiles.Select(static tile => tile.Tier).ToArray());

        // 两次独立查询分别落在写入的两侧：把 first.Tiles 和 second.Remaining 拼起来会得到
        // (旧盘, 99)，而这个组合在 S0/S1/S2 中都不存在。单次查询在固定暂停点的一致
        // 并不阻止调用方跨查询拼出从未存在过的状态，避免拼接要靠调用方自己的时序/重读。
        Assert.NotEqual(first.Remaining, second.Remaining);
        Assert.False(IsState(first.Tiles, second.Remaining, oldTiers, 100));
        Assert.False(IsState(first.Tiles, second.Remaining, newTiers, 100));
        Assert.False(IsState(first.Tiles, second.Remaining, newTiers, 99));
    }

    private static async Task<(ChessboardTilesView Before, ChessboardView Paused, ChessboardTilesView After)>
        RunPausedWriteAsync(CqrsResearchFixture fixture, ChessboardTile[] newCells)
    {
        // 屏障把一次真实写入拆成两段，测试因此能停在“Cells 已写、Remaining 未扣”的中间态。
        // 这是测试构造的暂停点；本实验默认 Core 配置未提供自动回滚，也不代表查询本身
        // 提供事务/快照能力。
        var beforeWrite = new RendezvousGate();
        var afterCells = new RendezvousGate();
        var writeTask = fixture.Context.SendCommandAsync(new SplitChessboardWriteCommand
        {
            Cells = newCells,
            BeforeWrite = beforeWrite,
            AfterCells = afterCells
        });
        Exception? pending = null;
        try
        {
            // S0：旧盘 + 100 步；第一次独立查询。屏障窗口内的查询带超时，只作卡死保护。
            await beforeWrite.WaitForEnteredAsync();
            var before = await fixture.Context.SendQueryAsync(new GetChessboardTilesQuery())
                .WaitAsync(RendezvousGate.Timeout);

            beforeWrite.Release();

            // S1：新盘 + 100 步。写入被 afterCells 屏障暂停，单次查询才有机会看到这个中间态；
            // 它只说明单次查询读到的是某一次模型状态，不能推广为任意并发下字段一致或快照隔离。
            await afterCells.WaitForEnteredAsync();
            var paused = await fixture.Context.SendQueryAsync(new GetChessboardQuery())
                .WaitAsync(RendezvousGate.Timeout);

            afterCells.Release();
            await writeTask.WaitAsync(RendezvousGate.Timeout);

            // S2：新盘 + 99 步；第二次独立查询。
            var after = await fixture.Context.SendQueryAsync(new GetChessboardTilesQuery());

            return (before, paused, after);
        }
        catch (Exception ex)
        {
            pending = ex;
            throw;
        }
        finally
        {
            // 断言/等待失败时也要放行屏障并等已启动的写入结束，避免遗留任务与 fixture 销毁交错。
            beforeWrite.Release();
            afterCells.Release();

            try
            {
                await writeTask.WaitAsync(RendezvousGate.Timeout);
            }
            catch when (pending is not null)
            {
                // 原始失败优先，这里只负责回收写入任务。
            }
        }
    }

    private static async Task SetupDeterministicBoardAsync(CqrsResearchFixture fixture, ChessboardTile[] cells)
    {
        await fixture.Context.SendCommandAsync(new NewGameCommand());
        await fixture.Context.SendCommandAsync(
            new ConfigureChessboardCommand { ProfileId = ChessboardProfile.Classic4Limited100.Id });
        await fixture.Context.SendCommandAsync(new ResetChessboardBudgetCommand());
        await fixture.Context.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells });
    }

    private static bool IsState(
        ChessboardTile[] cells,
        int remaining,
        int[] expectedCells,
        int expectedRemaining) =>
        remaining == expectedRemaining &&
        cells.Select(static tile => tile.Tier).SequenceEqual(expectedCells);
}
