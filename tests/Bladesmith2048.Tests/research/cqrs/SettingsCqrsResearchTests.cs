#pragma warning disable MA0048 // 研究文件：一个文件承载设置域实验链路的最小类型
using System.Globalization;
using Bladesmith2048.scripts.cqrs.setting.query;
using Bladesmith2048.scripts.framework.events;
using GFramework.Cqrs.Abstractions.Cqrs.Command;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Command;
using GFramework.Core.Extensions;
using GFramework.Core.Systems;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Setting;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Bladesmith2048.Tests.research.cqrs;

/// <summary>
///     设置域 CQRS 组合实验：真实 <c>SettingsModel</c> + <c>SettingsSystem</c>，
///     配研究用 <see cref="ResearchAudioSystem" /> 与不碰 Godot 的记录型 <see cref="IResetApplyAbleSettings" />。
/// </summary>
/// <remarks>
///     全部命令/查询都经真实 <c>Context.SendCommandAsync / SendQueryAsync</c>。
///     研究链路：入口命令只调 <see cref="ResearchAudioSystem" />；系统经查询取写前值、
///     发原子写命令、发 Apply 命令、再查询取写后值，返回 <see cref="VolumeChangeReceipt" />；
///     系统自身不 GetModel、不 GetSystem 其它系统。
///     历史框架观测（GFramework 0.7.1）：记录 <c>Game.SettingsSystem.Apply&lt;T&gt;()</c> 吸收应用器异常的行为特征。
///     现行生产契约已按第四批迁移为 <c>SettingsOrchestrationSystem</c> + <c>ApplySettingsSectionCommand</c>
///     （见 <c>SettingsClosedLoopTests</c>），通过 <c>ISettingsModel.AllApplicators()</c> 提供可观测的应用结果与事件闭环。
/// </remarks>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class SettingsCqrsResearchTests(ITestOutputHelper output)
{
    /// <summary>回执实验：单文件内先隔离验证双泛型命令能经真实上下文返回结果。</summary>
    [Fact]
    public async Task ResearchReceiptProbe_DualGenericCommandReturnsReceiptThroughRealContext()
    {
        await using var fixture = CqrsResearchFixture.CreateProbe();

        var receipt = await fixture.Context.SendCommandAsync(
            new ProbeWriteReceiptCommand(new ProbeWriteReceiptInput { Value = 9 }));

        Assert.Equal(9, receipt.Written);
        Assert.Equal(9, await fixture.Context.SendQueryAsync(new ProbeValueQuery()));
    }

    /// <summary>成功链路：入口命令经 <see cref="ResearchAudioSystem" /> 编排「原子写 → Apply」，查询快照反映新值，记录型应用器看到新值。</summary>
    [Fact]
    public async Task ResearchComposedVolumeChange_ApplySeesNewValue_SnapshotReflectsIt()
    {
        await using var fixture = SettingsResearchFixture.Create();

        var receipt = await fixture.Context.SendCommandAsync(
            new ResearchChangeVolumeCommand(new ResearchVolumeInput { Volume = 0.25f }));

        Assert.Equal(1f, receipt.Before);
        Assert.Equal(0.25f, receipt.After);

        var snapshot = await fixture.Context.SendQueryAsync(new GetCurrentSettingsQuery());
        Assert.Equal(0.25f, snapshot.MasterVolume);

        Assert.Equal(["apply:master=0.25"], fixture.Applicator.Journal);
    }

    /// <summary>
    ///     失败链路：Game.SettingsSystem.Apply 链路不向调用方传播应用器失败（无异常浮出）；
    ///     Model 保留已写入的值——框架没有自动事务回滚。
    ///     注意：普通命令异常经 Core dispatcher 会正常传播（另见探针测试），故非 dispatcher 吞异常。
    /// </summary>
    [Fact]
    public async Task ResearchApplicatorFailure_SettingsApplyDoesNotPropagate_ModelKeepsWrittenValue()
    {
        await using var fixture = SettingsResearchFixture.Create(applicatorFails: true);

        VolumeChangeReceipt? receipt = null;
        var observed = await Record.ExceptionAsync(async () =>
        {
            receipt = await fixture.Context.SendCommandAsync(
                new ResearchChangeVolumeCommand(new ResearchVolumeInput { Volume = 0.6f }));
        });
        Assert.Null(observed);
        var completedReceipt = Assert.IsType<VolumeChangeReceipt>(receipt);

        // 已观测（GFramework 0.7.1）：失败由 Game.SettingsSystem.Apply 链路吸收，调用方拿到回执而非异常。
        output.WriteLine($"已观测：Apply 异常传播形态 = 吞掉（无异常浮出）；失败后 MasterVolume = {completedReceipt.After.ToString(CultureInfo.InvariantCulture)}");
        Assert.Equal(1f, completedReceipt.Before);
        Assert.Equal(0.6f, completedReceipt.Requested);
        Assert.Equal(0.6f, completedReceipt.After);
        Assert.Equal(0.6f, receipt.Requested);
        Assert.Equal(0.6f, receipt.After);

        // Apply 失败不回滚写入：Model 与快照都保留新值。
        Assert.Equal(0.6f, fixture.Context.GetModel<ISettingsModel>()!.GetData<AudioSettings>().MasterVolume);
        Assert.Equal(0.6f, (await fixture.Context.SendQueryAsync(new GetCurrentSettingsQuery())).MasterVolume);

        // 记录型应用器在失败前已看到新值，且只被调用一次。
        Assert.Equal(["apply:master=0.6"], fixture.Applicator.Journal);
    }
}

/// <summary>
///     测试边界：覆盖 SettingsModel 的持久化 OnInit。
/// </summary>
/// <remarks>
///     SettingsModel.OnInit 会把已知数据类型注册进仓库；本测试以 (null, null) 构造且不持久化，
///     故覆盖为空实现（参照本项目 SceneRouter「空 OnInit 跳过基类依赖解析」的框架惯例）。
///     覆盖 OnInit 仅跳过持久化，不证明 SettingsModel 的加载/保存路径，也不证明 Godot 引擎生命周期。
///     数据读写、应用器注册/应用仍全部走真实 SettingsModel 实现。
/// </remarks>
internal sealed class ProbeSettingsModel() : SettingsModel<ISettingsDataRepository>(null, null)
{
    protected override void OnInit()
    {
    }
}

/// <summary>记录型应用器：不碰 Godot，也不产生第二份 AudioSettings（Data 直接取自真实模型）。</summary>
internal sealed record ProbeAudioApplicator(SettingsModel<ISettingsDataRepository> Model) : IResetApplyAbleSettings
{
    /// <summary>true 时 ApplyAsync 以异步异常收场（faulted Task，不同步抛出）。</summary>
    public bool FailOnApply { get; init; }

    private readonly List<string> _journal = [];

    public IReadOnlyList<string> Journal
    {
        get { lock (_journal) return [.. _journal]; }
    }

    public ISettingsData Data => Model.GetData<AudioSettings>();

    public Type DataType => typeof(AudioSettings);

    public Task ApplyAsync()
    {
        lock (_journal)
            _journal.Add($"apply:master={Model.GetData<AudioSettings>().MasterVolume.ToString(CultureInfo.InvariantCulture)}");
        return FailOnApply
            ? Task.FromException(new InvalidOperationException("intentional applicator failure"))
            : Task.CompletedTask;
    }

    public void Reset() => Model.GetData<AudioSettings>().Reset();
}

/// <summary>研究用输入：改主音量（与生产 ChangeMasterVolumeCommandInput 同构）。</summary>
internal sealed class ResearchVolumeInput : ICommandInput
{
    public float Volume { get; set; }
}

/// <summary>原子写：只改 Model 数据，不 Apply、不保存。</summary>
internal sealed class ResearchSetMasterVolumeCommand(ResearchVolumeInput input)
    : AbstractAsyncCommand<ResearchVolumeInput>(input)
{
    protected override Task OnExecuteAsync(ResearchVolumeInput input)
    {
        this.GetModel<ISettingsModel>()!.GetData<AudioSettings>().MasterVolume = input.Volume;
        return Task.CompletedTask;
    }
}

/// <summary>Apply 命令：经业务 System（SettingsSystem）触发记录型应用器。</summary>
internal sealed class ResearchApplySettingsCommand : AbstractAsyncCommand
{
    protected override async Task OnExecuteAsync() =>
        await this.GetSystem<ISettingsSystem>()!.Apply<ProbeAudioApplicator>().ConfigureAwait(false);
}

/// <summary>
///     研究用音频系统：演示业务 System 组合——读走查询、写走命令，自身不 GetModel、不 GetSystem 其它系统。
/// </summary>
internal sealed class ResearchAudioSystem : AbstractSystem
{
    /// <inheritdoc />
    protected override void OnInit()
    {
    }

    /// <summary>改主音量：查询取写前值 → 原子写 → Apply → 查询取写后值，返回回执。</summary>
    public async Task<VolumeChangeReceipt> ChangeVolumeAsync(ResearchVolumeInput input)
    {
        var before = (await this.SendQueryAsync(new GetCurrentSettingsQuery()).ConfigureAwait(false)).MasterVolume;
        await this.SendCommandAsync(new ResearchSetMasterVolumeCommand(input)).ConfigureAwait(false);
        await this.SendCommandAsync(new ResearchApplySettingsCommand()).ConfigureAwait(false);
        var after = (await this.SendQueryAsync(new GetCurrentSettingsQuery()).ConfigureAwait(false)).MasterVolume;
        return new VolumeChangeReceipt(before, input.Volume, after);
    }
}

/// <summary>入口命令：只调用 <see cref="ResearchAudioSystem" /> 并返回其回执（双泛型命令）。</summary>
internal sealed class ResearchChangeVolumeCommand(ResearchVolumeInput input)
    : AbstractAsyncCommand<ResearchVolumeInput, VolumeChangeReceipt>(input)
{
    protected override async Task<VolumeChangeReceipt> OnExecuteAsync(ResearchVolumeInput input) =>
        await this.GetSystem<ResearchAudioSystem>()!.ChangeVolumeAsync(input).ConfigureAwait(false);
}

/// <summary>命令回执：写前值 / 请求值 / 写后值。</summary>
internal sealed record VolumeChangeReceipt(float Before, float Requested, float After);

/// <summary>回执实验的最小输入。</summary>
internal sealed class ProbeWriteReceiptInput : ICommandInput
{
    public int Value { get; set; }
}

internal sealed record ProbeWriteReceipt(int Written);

/// <summary>回执实验：嵌套写探针模型后返回回执（不依赖设置域，隔离验证双泛型命令 API）。</summary>
internal sealed class ProbeWriteReceiptCommand(ProbeWriteReceiptInput input)
    : AbstractAsyncCommand<ProbeWriteReceiptInput, ProbeWriteReceipt>(input)
{
    protected override async Task<ProbeWriteReceipt> OnExecuteAsync(ProbeWriteReceiptInput input)
    {
        await this.SendCommandAsync(new SetProbeValueCommand { Value = input.Value }).ConfigureAwait(false);
        return new ProbeWriteReceipt(input.Value);
    }
}

/// <summary>设置域研究夹具：真实 Core 架构 + ProbeSettingsModel + SettingsSystem + ResearchAudioSystem + 记录型应用器。</summary>
internal sealed class SettingsResearchFixture : IAsyncDisposable
{
    private SettingsResearchFixture(ResearchArchitecture architecture, ChannelEventBus eventBus, ProbeAudioApplicator applicator)
    {
        Architecture = architecture;
        EventBus = eventBus;
        Applicator = applicator;
    }

    public ResearchArchitecture Architecture { get; }

    public ChannelEventBus EventBus { get; }

    public ProbeAudioApplicator Applicator { get; }

    public IArchitectureContext Context => Architecture.Context;

    public static SettingsResearchFixture Create(bool applicatorFails = false)
    {
        var eventBus = new ChannelEventBus();
        var model = new ProbeSettingsModel();
        var applicator = new ProbeAudioApplicator(model) { FailOnApply = applicatorFails };
        model.RegisterApplicator(applicator);

        var architecture = ResearchArchitecture.Create(
            arch =>
            {
                arch.RegisterModel(model);
                arch.RegisterSystem(new SettingsSystem());
                arch.RegisterSystem(new ResearchAudioSystem());
            },
            services =>
            {
                services.AddSingleton(eventBus);
                services.AddSingleton(typeof(IEventBus), eventBus);
            });

        architecture.Initialize();
        return new SettingsResearchFixture(architecture, eventBus, applicator);
    }

    public async ValueTask DisposeAsync()
    {
        await Architecture.DestroyAsync().ConfigureAwait(false);
        EventBus.ClearChannels();
    }
}
