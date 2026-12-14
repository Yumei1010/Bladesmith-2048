#pragma warning disable MA0048 // 研究夹具：一个文件承载同一条实验链路的多个最小类型
using Bladesmith2048.scripts.data.chessboard;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.random;
using Bladesmith2048.scripts.gate;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.system.chessboard;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Environment;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Architectures;
using GFramework.Core.Command;
using GFramework.Core.Environment;
using GFramework.Core.Extensions;
using GFramework.Core.Model;
using GFramework.Core.Query;
using Microsoft.Extensions.DependencyInjection;

namespace Bladesmith2048.Tests.research.cqrs;

/// <summary>
///     研究夹具的 xUnit 集合：架构会绑定进程级 <c>GameContext</c>，因此实验之间必须串行。
/// </summary>
[CollectionDefinition(CollectionName, DisableParallelization = true)]
public sealed class CqrsResearchCollection
{
    public const string CollectionName = "cqrs-research";
}

/// <summary>
///     最小 Core <see cref="Architecture" />：不引用任何 Godot 类型，装配点在 <see cref="OnInitialize" />。
/// </summary>
/// <remarks>
///     生产入口 <c>GameArchitecture</c> 走的是 Godot 的 <c>AbstractArchitecture</c>；本类只验证
///     GFramework.Core 的进程内 CQRS 行为，不覆盖 Godot 主线程同步保护或原生 UI。
/// </remarks>
internal sealed class ResearchArchitecture : Architecture
{
    private readonly Action<ResearchArchitecture> _configure;
    private readonly Action<IServiceCollection>? _configurator;

    private ResearchArchitecture(
        ArchitectureServices services,
        ArchitectureContext context,
        IEnvironment environment,
        Action<ResearchArchitecture> configure,
        Action<IServiceCollection>? configurator)
        : base(new ArchitectureConfiguration(), environment, services, context)
    {
        _configure = configure;
        _configurator = configurator;
    }

    /// <inheritdoc />
    public override Action<IServiceCollection>? Configurator => _configurator;

    /// <inheritdoc />
    protected override void OnInitialize() => _configure(this);

    /// <summary>创建并装配一个真实的 Core 架构（尚未初始化）。</summary>
    public static ResearchArchitecture Create(
        Action<ResearchArchitecture> configure,
        Action<IServiceCollection>? configurator = null,
        IEnvironment? environment = null)
    {
        var services = new ArchitectureServices();
        var context = new ArchitectureContext(services.Container);
        return new ResearchArchitecture(services, context, environment ?? new DefaultEnvironment(), configure, configurator);
    }
}

/// <summary>通用探针模型：只用来观察真实 dispatcher 下的读写时序。</summary>
internal sealed class ProbeModel : AbstractModel
{
    // 两个顶层命令会在屏障两侧并发写入，日志必须线程安全：List.Add 并发会丢记录，
    // 让实验随机失败。Value 故意不加锁——本实验要观察的正是非原子的“读-改-写”。
    private readonly Lock _journalLock = new();
    private readonly List<string> _journal = [];

    public int Value { get; private set; }

    /// <summary>日志快照（副本）：调用方拿到后不会看到后续追加。</summary>
    public IReadOnlyList<string> Journal
    {
        get
        {
            lock (_journalLock)
                return _journal.ToArray();
        }
    }

    public void WriteValue(int value)
    {
        Value = value;
        Record($"value:{value}");
    }

    public void Record(string entry)
    {
        lock (_journalLock)
            _journal.Add(entry);
    }

    protected override void OnInit()
    {
    }
}

/// <summary>写 Value；可选屏障把“已进入命令体但尚未落库”的窗口暴露给实验。</summary>
internal sealed class SetProbeValueCommand : AbstractAsyncCommand
{
    public required int Value { get; init; }

    /// <summary>可选屏障；为 null 时保持原行为（直接写，不等待）。</summary>
    public RendezvousGate? Gate { get; init; }

    protected override async Task OnExecuteAsync()
    {
        if (Gate is { } gate)
        {
            gate.Arrive();
            await gate.WaitForReleaseAsync().ConfigureAwait(false);
        }

        this.GetModel<ProbeModel>()!.WriteValue(Value);
    }
}

/// <summary>读 Value。</summary>
internal sealed class ProbeValueQuery : AbstractAsyncQuery<int>
{
    protected override Task<int> OnDoAsync() =>
        Task.FromResult(this.GetModel<ProbeModel>()!.Value);
}

/// <summary>命令嵌套命令，await 完成后再发查询：验证嵌套写对后续查询可见。</summary>
internal sealed class NestedWriteThenReadCommand : AbstractAsyncCommand
{
    public required int Value { get; init; }

    /// <summary>可选屏障，透传给嵌套写，用来把外层命令停在子写落库之前。</summary>
    public RendezvousGate? Gate { get; init; }

    protected override async Task OnExecuteAsync()
    {
        await this.SendCommandAsync(new SetProbeValueCommand { Value = Value, Gate = Gate })
            .ConfigureAwait(false);
        var observed = await this.SendQueryAsync(new ProbeValueQuery()).ConfigureAwait(false);
        this.GetModel<ProbeModel>()!.Record($"nested-read:{observed}");
    }
}

/// <summary>一个会异步失败的命令（用已完成 faulted Task，避免同步抛异常影响观测）。</summary>
internal sealed class ThrowProbeCommand : AbstractAsyncCommand
{
    protected override Task OnExecuteAsync() =>
        Task.FromException(new InvalidOperationException("intentional probe failure"));
}

/// <summary>先写成功、再让后续命令失败：观察框架是否自动回滚前一步写入。</summary>
internal sealed class WriteThenFailCommand : AbstractAsyncCommand
{
    public required int Value { get; init; }

    protected override async Task OnExecuteAsync()
    {
        await this.SendCommandAsync(new SetProbeValueCommand { Value = Value }).ConfigureAwait(false);
        await this.SendCommandAsync(new ThrowProbeCommand()).ConfigureAwait(false);
    }
}

/// <summary>
///     手动屏障：到达 / 两次到达 / 放行信号全部由测试侧控制，不使用任何 sleep/延时。
/// </summary>
/// <remarks>
///     所有等待都带 <see cref="Timeout" />，它只作卡死保护：超时意味着屏障没被正确放行，
///     而不是靠时间窗口去“凑”并发。
/// </remarks>
internal sealed class RendezvousGate
{
    /// <summary>屏障等待上限，只用于把死锁变成可诊断的失败。</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _bothEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrivals;

    /// <summary>第一次到达（任一线程）。</summary>
    public Task Entered => _entered.Task;

    /// <summary>独立于 <see cref="Entered" /> 的“两次到达”信号，用于确证两个命令同时在屏障处。</summary>
    public Task BothEntered => _bothEntered.Task;

    public int ArrivalCount => Volatile.Read(ref _arrivals);

    public void Arrive()
    {
        if (Interlocked.Increment(ref _arrivals) >= 2)
            _bothEntered.TrySetResult();

        _entered.TrySetResult();
    }

    public Task WaitForEnteredAsync() => Entered.WaitAsync(Timeout);

    public Task WaitForBothEnteredAsync() => BothEntered.WaitAsync(Timeout);

    public Task WaitForReleaseAsync() => _release.Task.WaitAsync(Timeout);

    public void Release() => _release.TrySetResult();
}

/// <summary>
///     读-屏障-写：两个顶层命令各自读取同一初值，屏障期间同时在场即可发生交错。
/// </summary>
internal sealed class RendezvousIncrementCommand : AbstractAsyncCommand
{
    public required string Name { get; init; }

    public required RendezvousGate Gate { get; init; }

    protected override async Task OnExecuteAsync()
    {
        // 第一行同步记录“已进入命令体”，用于判断第二个顶层命令是否在第一个释放前入场。
        this.GetModel<ProbeModel>()!.Record($"{Name}:enter");
        var before = await this.SendQueryAsync(new ProbeValueQuery()).ConfigureAwait(false);
        this.GetModel<ProbeModel>()!.Record($"{Name}:read:{before}");
        Gate.Arrive();
        await Gate.WaitForReleaseAsync().ConfigureAwait(false);
        await this.SendCommandAsync(new SetProbeValueCommand { Value = before + 1 }).ConfigureAwait(false);
        this.GetModel<ProbeModel>()!.Record($"{Name}:wrote:{before + 1}");
    }
}

/// <summary>真实架构 + 通用探针；Dispose 时走框架销毁并解绑 GameContext。</summary>
internal sealed class CqrsResearchFixture : IAsyncDisposable
{
    private CqrsResearchFixture(ResearchArchitecture architecture, ChannelEventBus eventBus)
    {
        Architecture = architecture;
        EventBus = eventBus;
    }

    public ResearchArchitecture Architecture { get; }

    public ChannelEventBus EventBus { get; }

    public IArchitectureContext Context => Architecture.Context;

    public static CqrsResearchFixture CreateProbe()
    {
        var bus = new ChannelEventBus();
        var architecture = ResearchArchitecture.Create(
            static arch => arch.RegisterModel(new ProbeModel()),
            services =>
            {
                services.AddSingleton(bus);
                services.AddSingleton(typeof(IEventBus), bus);
            });

        architecture.Initialize();
        return new CqrsResearchFixture(architecture, bus);
    }

    /// <summary>
    ///     真实棋盘最小装配：Core 架构 + ChessboardModel + ChessboardOperationGate + Move/Start 双业务系统 + 真实配方目录 + GameRandom + 频段事件总线。
    ///     不装 Godot / GameArchitecture / UI。
    /// </summary>
    public static CqrsResearchFixture CreateChessboard(
        IEnvironment? environment = null,
        Func<ILogger>? traceLoggerFactory = null,
        bool enableExecutionPipeline = false,
        TileRecipeCatalog? recipeCatalog = null,
        GameRandom? gameRandom = null)
    {
        var bus = new ChannelEventBus();
        var architecture = ResearchArchitecture.Create(
            arch =>
            {
                arch.RegisterUtility(gameRandom ?? new GameRandom());
                arch.RegisterUtility(recipeCatalog ?? Boards.CreateRecipeCatalog());
                arch.RegisterUtility(new ChessboardOperationGate());

                arch.RegisterModel(new ChessboardModel());

                arch.RegisterSystem(new ChessboardMoveSystem());
                arch.RegisterSystem(new ChessboardStartSystem());
            },
            services =>
            {
                if (enableExecutionPipeline)
                {
                    services.AddExecutionPipeline(bus, traceLoggerFactory);
                }
                else
                {
                    services.AddSingleton(bus);
                    services.AddSingleton(typeof(IEventBus), bus);
                }
            },
            environment);

        architecture.Initialize();
        return new CqrsResearchFixture(architecture, bus);
    }

    public async ValueTask DisposeAsync()
    {
        await Architecture.DestroyAsync().ConfigureAwait(false);
        EventBus.ClearChannels();
    }
}
