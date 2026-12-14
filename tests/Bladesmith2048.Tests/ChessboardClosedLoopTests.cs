#pragma warning disable MA0048 // 闭环测试夹具：文件内组织环境桩与日志捕获器
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.cqrs.chessboard.events;
using Bladesmith2048.scripts.data.chessboard;
using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.enums.move_direction;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.logging;
using Bladesmith2048.scripts.framework.random;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.Tests.research.cqrs;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Environment;
using GFramework.Core.Extensions;
using GFramework.Game.Config.Generated;

namespace Bladesmith2048.Tests;

/// <summary>
///     棋盘核心验证闭环契约测试：覆盖快照首帧、Trace 树、门控并发、环境守卫、
///     规则切盘无重入、轻量结果事件与 Memento 故障自动回滚。
/// </summary>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class ChessboardClosedLoopTests
{
    [Fact]
    public async Task RequestSnapshot_发布带版本与RequestId的一致快照与Applied结果()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard(enableExecutionPipeline: true);
        var snapshots = new List<ChessboardSnapshotReadyEvent>();
        var results = new List<ChessboardRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<ChessboardSnapshotReadyEvent>(ChannelConstants.Gameplay, snapshots.Add);
        fixture.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(ChannelConstants.Gameplay, results.Add);

        await fixture.Context.SendCommandAsync(new NewGameCommand("req-new-1"));
        results.Clear();

        await fixture.Context.SendCommandAsync(new RequestChessboardSnapshotCommand("req-snap-1"));

        var snapshot = Assert.Single(snapshots);
        var model = fixture.Context.GetModel<ChessboardModel>()!;
        Assert.Equal("req-snap-1", snapshot.RequestId);
        Assert.Equal(model.StateVersion, snapshot.StateVersion);
        Assert.Equal(1, snapshot.StateVersion);
        Assert.Equal(model.Profile.Id, snapshot.ProfileId);
        Assert.Equal<int>(model.Cells.ToArray().Select(static t => t.Tier), snapshot.View.Cells);

        var result = Assert.Single(results);
        Assert.Equal("req-snap-1", result.RequestId);
        Assert.Equal(nameof(RequestChessboardSnapshotCommand), result.Operation);
        Assert.Equal(OperationOutcome.Applied, result.Outcome);
        Assert.Null(result.Reason);
    }

    [Fact]
    public async Task MoveCommand_递增StateVersion_按序发事件并输出完整Trace树与生成位置等级()
    {
        var entries = new List<LogEntry>();
        using var logProvider = new SessionFileLoggerFactoryProvider(new LogCaptureAppender(entries))
        {
            MinLevel = LogLevel.Trace
        };
        var traceLogger = logProvider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory);
        var random = new GameRandom();
        random.Reseed(2048);

        await using var fixture = CqrsResearchFixture.CreateChessboard(
            traceLoggerFactory: () => traceLogger,
            enableExecutionPipeline: true,
            gameRandom: random);

        var timeline = new List<string>();
        ChessboardChangedEvent? changed = null;
        ChessboardRequestResultEvent? result = null;
        fixture.EventBus.RegisterOnChannel<ChessboardChangedEvent>(
            ChannelConstants.Gameplay,
            e =>
            {
                changed = e;
                timeline.Add("changed");
            });
        fixture.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(
            ChannelConstants.Gameplay,
            e =>
            {
                result = e;
                timeline.Add("result");
            });

        await SetupBoardAsync(fixture, ChessboardProfile.Classic4Limited100, (0, 2), (1, 2));
        entries.Clear();
        timeline.Clear();
        var versionBefore = fixture.Context.GetModel<ChessboardModel>()!.StateVersion;

        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Left }, "req-move-77"));

        Assert.Equal(["changed", "result"], timeline);
        Assert.NotNull(changed);
        Assert.Equal(versionBefore + 1, changed!.StateVersion);
        Assert.NotNull(result);
        Assert.Equal("req-move-77", result!.RequestId);
        Assert.Equal(OperationOutcome.Applied, result.Outcome);
        Assert.Null(result.Reason);

        AssertMoveTraceTree(entries, "req-move-77", versionBefore + 1);
    }

    [Fact]
    public async Task MoveCommand_拒绝与无变化路径_不改版本不发变化事件并精确回报原因()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard(enableExecutionPipeline: true);
        var changed = new List<ChessboardChangedEvent>();
        var results = new List<ChessboardRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<ChessboardChangedEvent>(ChannelConstants.Gameplay, changed.Add);
        fixture.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(ChannelConstants.Gameplay, results.Add);

        await SetupBoardAsync(fixture, ChessboardProfile.Classic4Limited100, (0, 2));
        changed.Clear();
        results.Clear();
        var version = fixture.Context.GetModel<ChessboardModel>()!.StateVersion;

        // 1. 4 向规则下走斜向 -> Rejected(DirectionNotAllowed)
        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.LeftUp }, "req-dir"));

        // 2. 单块贴左边再左滑 -> NoChange(Blocked)
        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Left }, "req-blocked"));

        // 3. 步数耗尽后移动 -> Rejected(NoMovesLeft)
        await fixture.Context.SendCommandAsync(new SetChessboardRemainingCommand { Remaining = 0 });
        await fixture.Context.SendCommandAsync(
            new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Right }, "req-empty-budget"));

        Assert.Empty(changed);
        Assert.Equal(version, fixture.Context.GetModel<ChessboardModel>()!.StateVersion);
        Assert.Equal(3, results.Count);

        AssertResult(results[0], "req-dir", OperationOutcome.Rejected, "DirectionNotAllowed");
        AssertResult(results[1], "req-blocked", OperationOutcome.NoChange, "Blocked");
        AssertResult(results[2], "req-empty-budget", OperationOutcome.Rejected, "NoMovesLeft");
    }

    [Fact]
    public async Task SetChessboardRules_生产环境拒绝且零副作用()
    {
        await using var prod = CqrsResearchFixture.CreateChessboard(
            environment: new NamedEnvironment(GameConstants.Main),
            enableExecutionPipeline: true);
        var results = new List<ChessboardRequestResultEvent>();
        var rules = new List<ChessboardRulesChangedEvent>();
        prod.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(ChannelConstants.Gameplay, results.Add);
        prod.EventBus.RegisterOnChannel<ChessboardRulesChangedEvent>(ChannelConstants.Gameplay, rules.Add);

        await prod.Context.SendCommandAsync(
            new SetChessboardRulesCommand(
                new SetChessboardRulesCommandInput { ProfileId = ChessboardProfile.EightWayEndless.Id },
                "req-prod-rule"));

        var model = prod.Context.GetModel<ChessboardModel>()!;
        Assert.Equal(ChessboardProfile.Classic4Endless.Id, model.Profile.Id);
        Assert.Equal(0, model.StateVersion);
        Assert.Empty(rules);
        AssertResult(Assert.Single(results), "req-prod-rule", OperationOutcome.Rejected, "EnvironmentNotAllowed");
    }

    [Fact]
    public async Task SetChessboardRules_开发环境支持同尺寸显式重置预算与改尺寸无重入()
    {
        await using var dev = CqrsResearchFixture.CreateChessboard(
            environment: new NamedEnvironment(GameConstants.Development),
            enableExecutionPipeline: true);
        var devChanged = new List<ChessboardChangedEvent>();
        var devRules = new List<ChessboardRulesChangedEvent>();
        var devResults = new List<ChessboardRequestResultEvent>();
        dev.EventBus.RegisterOnChannel<ChessboardChangedEvent>(ChannelConstants.Gameplay, devChanged.Add);
        dev.EventBus.RegisterOnChannel<ChessboardRulesChangedEvent>(ChannelConstants.Gameplay, devRules.Add);
        dev.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(ChannelConstants.Gameplay, devResults.Add);

        await SetupBoardAsync(dev, ChessboardProfile.Classic4Endless, (0, 8));
        devChanged.Clear();
        devRules.Clear();
        devResults.Clear();

        await dev.Context.SendCommandAsync(
            new SetChessboardRulesCommand(
                new SetChessboardRulesCommandInput { ProfileId = ChessboardProfile.Classic4Limited100.Id },
                "req-same-size"));

        var devModel = dev.Context.GetModel<ChessboardModel>()!;
        Assert.Equal(ChessboardProfile.Classic4Limited100.Id, devModel.Profile.Id);
        Assert.Equal(100, devModel.Remaining);
        Assert.Equal(8, devModel[0].Tier);
        Assert.Empty(devChanged);
        Assert.Equal(devModel.StateVersion, Assert.Single(devRules).StateVersion);
        AssertResult(Assert.Single(devResults), "req-same-size", OperationOutcome.Applied, null);

        // 先构造 5×5，再通过 SetChessboardRulesCommand 切回 4×4 触发 resized 分支（验证无门重入）
        devModel.Configure(ChessboardProfile.Classic4Endless with { Rows = 5, Cols = 5 });
        devChanged.Clear();
        devResults.Clear();

        await dev.Context.SendCommandAsync(
            new SetChessboardRulesCommand(
                new SetChessboardRulesCommandInput { ProfileId = ChessboardProfile.Classic4Endless.Id },
                "req-resize"));

        Assert.Equal(4, devModel.Rows);
        Assert.Equal(4, devModel.Cols);
        Assert.Equal(2, devModel.Cells.ToArray().Count(static tile => !tile.IsEmpty));
        Assert.Equal(devModel.StateVersion, Assert.Single(devChanged).StateVersion);
        AssertResult(Assert.Single(devResults), "req-resize", OperationOutcome.Applied, null);
    }

    [Fact]
    public async Task 并发Move与NewGame经执行门串行化_事件StateVersion严格单调且状态一致()
    {
        await using var fixture = CqrsResearchFixture.CreateChessboard(enableExecutionPipeline: true);
        var gateLock = new Lock();
        var versions = new List<long>();
        var resultRequestIds = new HashSet<string>(StringComparer.Ordinal);
        fixture.EventBus.RegisterOnChannel<ChessboardChangedEvent>(
            ChannelConstants.Gameplay,
            e =>
            {
                lock (gateLock)
                {
                    versions.Add(e.StateVersion);
                }
            });
        fixture.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(
            ChannelConstants.Gameplay,
            e =>
            {
                lock (gateLock)
                {
                    resultRequestIds.Add(e.RequestId);
                }
            });

        await fixture.Context.SendCommandAsync(new NewGameCommand("req-init"));

        var tasks = new List<Task>();
        var directions = new[] { MoveDirection.Left, MoveDirection.Up, MoveDirection.Right, MoveDirection.Down };
        var expectedIds = new List<string>();

        for (var i = 0; i < 20; i++)
        {
            var index = i;
            var requestId = $"req-concurrent-{index}";
            expectedIds.Add(requestId);
            tasks.Add(Task.Run(() => index % 5 == 0
                ? fixture.Context.SendCommandAsync(new NewGameCommand(requestId))
                : fixture.Context.SendCommandAsync(
                    new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = directions[index % directions.Length] }, requestId))));
        }

        await Task.WhenAll(tasks);

        Assert.NotEmpty(versions);
        for (var i = 1; i < versions.Count; i++)
        {
            Assert.True(versions[i] > versions[i - 1],
                $"Changed event StateVersion must be strictly monotonic: {versions[i - 1]} -> {versions[i]}");
        }

        var model = fixture.Context.GetModel<ChessboardModel>()!;
        Assert.Equal(model.StateVersion, versions[^1]);
        Assert.All(expectedIds, id => Assert.Contains(id, resultRequestIds));
    }

    [Fact]
    public async Task MoveCommand_写后步骤失败时通过Memento原子回滚且零变化事件()
    {
        // 只提供 2 档配方，但配置 TwoChance=0.0 强制掷 4 档：
        // MergeChessboardCommand 先成功把合并结果写入模型，随后 SpawnChessboardTileCommand 抛异常触发自动回滚。
        var smallOnlyCatalog = new TileRecipeCatalog(
        [
            new ChessboardTileConfig
            {
                Id = "only_small",
                Ore = "Hematite",
                Tier = 2,
                Iron = 10,
                MustHave = "Ti",
                MustHaveAmount = 5,
                SpawnWeight = 100
            }
        ]);

        await using var fixture = CqrsResearchFixture.CreateChessboard(
            enableExecutionPipeline: true,
            recipeCatalog: smallOnlyCatalog);

        var model = fixture.Context.GetModel<ChessboardModel>()!;
        model.Configure(ChessboardProfile.Classic4Limited100 with { TwoChance = 0.0 });
        model.ResetBudget();
        var tile0 = new ChessboardTile(2).With(Elements.Fe, 10).With(Elements.Ti, 5);
        var tile1 = new ChessboardTile(2).With(Elements.Fe, 10).With(Elements.C, 3);
        model.SetCell(0, tile0);
        model.SetCell(1, tile1);
        model.AdvanceVersion();

        var expectedCells = model.Cells.ToArray();
        var expectedRemaining = model.Remaining;
        var expectedVersion = model.StateVersion;

        var changed = new List<ChessboardChangedEvent>();
        var results = new List<ChessboardRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<ChessboardChangedEvent>(ChannelConstants.Gameplay, changed.Add);
        fixture.EventBus.RegisterOnChannel<ChessboardRequestResultEvent>(ChannelConstants.Gameplay, results.Add);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Context.SendCommandAsync(
                new MoveChessboardCommand(new MoveChessboardCommandInput { Direction = MoveDirection.Left }, "req-rollback-1")));

        // 权威状态必须完全恢复到写前快照（包括合并前格子与元素成分、剩余次数与版本号）
        Assert.True(expectedCells.AsSpan().SequenceEqual(model.Cells));
        Assert.Equal(expectedRemaining, model.Remaining);
        Assert.Equal(expectedVersion, model.StateVersion);
        Assert.Empty(changed);
        AssertResult(Assert.Single(results), "req-rollback-1", OperationOutcome.Failed, "InternalError");

        // 执行门必须干净释放：后续只读快照请求能正常通过
        await fixture.Context.SendCommandAsync(new RequestChessboardSnapshotCommand("req-after-rollback"));
        Assert.Contains(results, static r =>
            string.Equals(r.RequestId, "req-after-rollback", StringComparison.Ordinal) &&
            r.Outcome == OperationOutcome.Applied);
    }

    private static async Task SetupBoardAsync(
        CqrsResearchFixture fixture,
        ChessboardProfile profile,
        params (int Index, int Tier)[] tiles)
    {
        await fixture.Context.SendCommandAsync(new ConfigureChessboardCommand { ProfileId = profile.Id });
        await fixture.Context.SendCommandAsync(new ResetChessboardBudgetCommand());
        var cells = new ChessboardTile[profile.CellCount];
        foreach (var (index, tier) in tiles)
        {
            cells[index] = new ChessboardTile(tier);
        }

        await fixture.Context.SendCommandAsync(new SetChessboardCellsCommand { Cells = cells });
    }

    private static void AssertResult(
        ChessboardRequestResultEvent actual,
        string expectedRequestId,
        OperationOutcome expectedOutcome,
        string? expectedReason)
    {
        Assert.Equal(expectedRequestId, actual.RequestId);
        Assert.Equal(expectedOutcome, actual.Outcome);
        Assert.Equal(expectedReason, actual.Reason);
    }

    private static void AssertMoveTraceTree(List<LogEntry> entries, string requestId, long expectedVersion)
    {
        Assert.NotEmpty(entries);
        Assert.All(entries, e =>
        {
            Assert.Equal(LogLevel.Trace, e.Level);
            Assert.Equal(ExecutionTraceScope.TraceLoggerCategory, e.LoggerName);
            Assert.Equal(requestId, e.GetAllProperties()["requestId"]);
        });

        var rootStarted = entries.First(static e =>
            Equals(e.GetAllProperties()["operation"], nameof(MoveChessboardCommand)) &&
            Equals(e.GetAllProperties()["phase"], "started"));
        var rootStepId = (string)rootStarted.GetAllProperties()["stepId"]!;
        Assert.Equal("Left", rootStarted.GetAllProperties()["direction"]);

        var spawnCompleted = entries.Single(static e =>
            Equals(e.GetAllProperties()["operation"], nameof(SpawnChessboardTileCommand)) &&
            Equals(e.GetAllProperties()["phase"], "completed"));
        var spawnProps = spawnCompleted.GetAllProperties();
        Assert.Equal(rootStepId, spawnProps["parentStepId"]);
        Assert.Equal(true, spawnProps["spawned"]);
        Assert.InRange(Convert.ToInt32(spawnProps["cellIndex"], CultureInfo.InvariantCulture), 0, 15);
        Assert.Contains(Convert.ToInt32(spawnProps["tier"], CultureInfo.InvariantCulture), new[] { 2, 4 });

        var versionCompleted = entries.Single(static e =>
            Equals(e.GetAllProperties()["operation"], nameof(AdvanceChessboardVersionCommand)) &&
            Equals(e.GetAllProperties()["phase"], "completed"));
        Assert.Equal(expectedVersion, versionCompleted.GetAllProperties()["stateVersion"]);

        // Query 单记约束：GetChessboardTilesQuery 与 CaptureChessboardMementoQuery 不应出现 started 阶段
        Assert.DoesNotContain(entries, static e =>
            ((string)e.GetAllProperties()["operation"]!).EndsWith("Query", StringComparison.Ordinal) &&
            Equals(e.GetAllProperties()["phase"], "started"));
    }

    private sealed class NamedEnvironment(string name) : EnvironmentBase
    {
        public override string Name { get; } = name;

        public override void Initialize()
        {
        }
    }

    private sealed class LogCaptureAppender(List<LogEntry> entries) : ILogAppender
    {
        private readonly Lock _lock = new();

        public void Append(LogEntry entry)
        {
            lock (_lock)
            {
                entries.Add(entry);
            }
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}
