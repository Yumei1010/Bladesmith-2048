#pragma warning disable MA0048 // 设置闭环测试夹具：文件内组织记录型应用器、内存仓库与日志捕获器
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bladesmith2048.scripts.console;
using Bladesmith2048.scripts.console.handlers;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.audio.command;
using Bladesmith2048.scripts.cqrs.audio.command.input;
using Bladesmith2048.scripts.cqrs.graphics.command;
using Bladesmith2048.scripts.cqrs.graphics.command.input;
using Bladesmith2048.scripts.cqrs.setting.command;
using Bladesmith2048.scripts.cqrs.setting.command.input;
using Bladesmith2048.scripts.cqrs.setting.events;
using Bladesmith2048.scripts.cqrs.setting.query;
using Bladesmith2048.scripts.data.setting;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.logging;
using Bladesmith2048.scripts.model.setting;
using Bladesmith2048.scripts.system.setting;
using Bladesmith2048.Tests.research.cqrs;
using GFramework.Core.Abstractions.Data;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Command;
using GFramework.Core.Extensions;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Setting;

namespace Bladesmith2048.Tests;

/// <summary>
///     设置域完整闭环契约测试：验证原子写 + 可观测应用拆分、模型写入 vs 引擎生效区分、
///     参数校验/NoChange、快照事件、Trace 树、控制台/UI 共用入口与保存重载往返。
/// </summary>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class SettingsClosedLoopTests
{
    [Fact]
    public async Task RequestSnapshot_发布一致版本快照与Applied结果()
    {
        await using var fixture = await SettingsClosedLoopFixture.CreateAsync();
        var snapshots = new List<SettingsSnapshotReadyEvent>();
        var results = new List<SettingsRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<SettingsSnapshotReadyEvent>(ChannelConstants.Ui, snapshots.Add);
        fixture.EventBus.RegisterOnChannel<SettingsRequestResultEvent>(ChannelConstants.Ui, results.Add);

        await fixture.Context.SendCommandAsync(new RequestSettingsSnapshotCommand("req-settings-snap"));

        var snap = Assert.Single(snapshots);
        Assert.Equal("req-settings-snap", snap.RequestId);
        Assert.Equal(0, snap.StateVersion);
        Assert.Equal(1f, snap.View.MasterVolume);

        var res = Assert.Single(results);
        Assert.Equal("req-settings-snap", res.RequestId);
        Assert.Equal(OperationOutcome.Applied, res.Outcome);
        Assert.False(res.ModelUpdated);
        Assert.True(res.EngineApplied);
    }

    [Fact]
    public async Task 音频画面语言入口_逐段原子写并仅触发所属应用器且输出完整Trace()
    {
        var entries = new List<LogEntry>();
        using var logProvider = new SessionFileLoggerFactoryProvider(new CaptureAppender(entries))
        {
            MinLevel = LogLevel.Trace
        };
        var traceLogger = logProvider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory);

        await using var fixture = await SettingsClosedLoopFixture.CreateAsync(traceLoggerFactory: () => traceLogger);
        var changed = new List<SettingsChangedEvent>();
        var results = new List<SettingsRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<SettingsChangedEvent>(ChannelConstants.Ui, changed.Add);
        fixture.EventBus.RegisterOnChannel<SettingsRequestResultEvent>(ChannelConstants.Ui, results.Add);

        await fixture.Context.SendCommandAsync(new ChangeMasterVolumeCommand(
            new ChangeMasterVolumeCommandInput { Volume = 0.5f }, "req-vol-m"));
        await fixture.Context.SendCommandAsync(new ChangeBgmVolumeCommand(
            new ChangeBgmVolumeCommandInput { Volume = 0.4f }, "req-vol-b"));
        await fixture.Context.SendCommandAsync(new ChangeSfxVolumeCommand(
            new ChangeSfxVolumeCommandInput { Volume = 0.3f }, "req-vol-s"));
        await fixture.Context.SendCommandAsync(new SetFullscreenCommand(
            new SetFullscreenCommandInput { Fullscreen = true }, "req-fs"));
        await fixture.Context.SendCommandAsync(new ChangeResolutionCommand(
            new ChangeResolutionCommandInput { Width = 1280, Height = 720 }, "req-res"));
        await fixture.Context.SendCommandAsync(new ChangeLanguageCommand(
            new ChangeLanguageCommandInput { Language = "eng" }, "req-lang"));

        Assert.Equal(6, changed.Count);
        Assert.Equal(new long[] { 1, 2, 3, 4, 5, 6 }, changed.Select(static e => e.StateVersion).ToArray());
        Assert.All(changed, static e => Assert.True(e.EngineApplied && e.ApplyError is null));
        Assert.All(results, static r => Assert.Equal((OperationOutcome.Applied, true, true), (r.Outcome, r.ModelUpdated, r.EngineApplied)));

        Assert.Equal((3, 2, 1), (fixture.AudioApplicator.ApplyCount, fixture.GraphicsApplicator.ApplyCount, fixture.LocalizationApplicator.ApplyCount));

        var current = await fixture.Context.SendQueryAsync(new GetCurrentSettingsQuery());
        Assert.Equal((0.5f, 0.4f, 0.3f, true, 1280, 720, "eng"),
            (current.MasterVolume, current.BgmVolume, current.SfxVolume, current.Fullscreen, current.ResolutionWidth, current.ResolutionHeight, current.Language));

        // 验证 Trace 树捕获了入口与嵌套 ApplySettingsSectionCommand
        var applyTrace = entries.First(static e =>
            Equals(e.GetAllProperties()["requestId"], "req-vol-m") &&
            Equals(e.GetAllProperties()["operation"], nameof(ApplySettingsSectionCommand)) &&
            Equals(e.GetAllProperties()["phase"], "completed"));
        Assert.Equal(true, applyTrace.GetAllProperties()["succeeded"]);
        Assert.Equal(1, applyTrace.GetAllProperties()["appliedCount"]);
    }

    [Fact]
    public async Task 引擎应用失败时_明确区分模型目标值已更新与引擎应用失败()
    {
        await using var fixture = await SettingsClosedLoopFixture.CreateAsync(audioApplyFails: true);
        var changed = new List<SettingsChangedEvent>();
        var results = new List<SettingsRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<SettingsChangedEvent>(ChannelConstants.Ui, changed.Add);
        fixture.EventBus.RegisterOnChannel<SettingsRequestResultEvent>(ChannelConstants.Ui, results.Add);

        await fixture.Context.SendCommandAsync(new ChangeMasterVolumeCommand(
            new ChangeMasterVolumeCommandInput { Volume = 0.42f }, "req-audio-fail"));

        var model = fixture.Context.GetModel<ISettingsModel>()!;
        Assert.Equal(0.42f, model.GetData<AudioSettings>().MasterVolume);

        var evt = Assert.Single(changed);
        Assert.Equal(1, evt.StateVersion);
        Assert.Equal(0.42f, evt.View.MasterVolume);
        Assert.False(evt.EngineApplied);
        Assert.Contains("audio bus unavailable", evt.ApplyError, StringComparison.Ordinal);

        var res = Assert.Single(results);
        Assert.Equal("req-audio-fail", res.RequestId);
        Assert.Equal(OperationOutcome.Failed, res.Outcome);
        Assert.Equal("ApplyFailed", res.Reason);
        Assert.True(res.ModelUpdated);
        Assert.False(res.EngineApplied);
    }

    [Fact]
    public async Task 非法参数拒绝与同值NoChange_零写入零应用零变化事件()
    {
        await using var fixture = await SettingsClosedLoopFixture.CreateAsync();
        var changed = new List<SettingsChangedEvent>();
        var results = new List<SettingsRequestResultEvent>();
        fixture.EventBus.RegisterOnChannel<SettingsChangedEvent>(ChannelConstants.Ui, changed.Add);
        fixture.EventBus.RegisterOnChannel<SettingsRequestResultEvent>(ChannelConstants.Ui, results.Add);

        await fixture.Context.SendCommandAsync(new ChangeMasterVolumeCommand(
            new ChangeMasterVolumeCommandInput { Volume = 1.5f }, "req-bad-vol"));
        await fixture.Context.SendCommandAsync(new ChangeResolutionCommand(
            new ChangeResolutionCommandInput { Width = 100, Height = 100 }, "req-bad-res"));
        await fixture.Context.SendCommandAsync(new ChangeLanguageCommand(
            new ChangeLanguageCommandInput { Language = "   " }, "req-bad-lang"));
        await fixture.Context.SendCommandAsync(new ChangeMasterVolumeCommand(
            new ChangeMasterVolumeCommandInput { Volume = 1f }, "req-same-vol"));

        Assert.Empty(changed);
        Assert.Equal(0, fixture.AudioApplicator.ApplyCount);
        Assert.Equal(0, fixture.GraphicsApplicator.ApplyCount);
        Assert.Equal(0, fixture.LocalizationApplicator.ApplyCount);

        Assert.Equal(4, results.Count);
        Assert.Equal((OperationOutcome.Rejected, "InvalidVolume"), (results[0].Outcome, results[0].Reason));
        Assert.Equal((OperationOutcome.Rejected, "InvalidResolution"), (results[1].Outcome, results[1].Reason));
        Assert.Equal((OperationOutcome.Rejected, "InvalidLanguage"), (results[2].Outcome, results[2].Reason));
        Assert.Equal((OperationOutcome.NoChange, "Unchanged"), (results[3].Outcome, results[3].Reason));
    }

    [Fact]
    public async Task 控制台与UI共用入口_保存后重载恢复且ResetAll触发全部分组应用()
    {
        var repository = new InMemorySettingsRepository();
        await using (var firstSession = await SettingsClosedLoopFixture.CreateAsync(repository: repository))
        {
            var output = new RecordingConsoleOutput();
            var consoleContext = new ConsoleCommandContext(null!, firstSession.Context, output);

            Assert.True((await new SettingsVolumeConsoleCommandHandler()
                .ExecuteAsync(consoleContext, ["master", "0.25"])).Success);
            Assert.True((await new SettingsResolutionConsoleCommandHandler()
                .ExecuteAsync(consoleContext, ["1600", "900"])).Success);
            Assert.True((await new SettingsFullscreenConsoleCommandHandler()
                .ExecuteAsync(consoleContext, ["on"])).Success);
            Assert.True((await new SettingsLanguageConsoleCommandHandler()
                .ExecuteAsync(consoleContext, ["eng"])).Success);
            Assert.True((await new SettingsSaveConsoleCommandHandler()
                .ExecuteAsync(consoleContext, [])).Success);

            // 验证 ResetAll 入口（与 OptionPanel Undo 与 settings reset 共用）
            var resetEvents = new List<SettingsChangedEvent>();
            firstSession.EventBus.RegisterOnChannel<SettingsChangedEvent>(ChannelConstants.Ui, resetEvents.Add);
            var audioBeforeReset = firstSession.AudioApplicator.ApplyCount;
            var graphicsBeforeReset = firstSession.GraphicsApplicator.ApplyCount;
            var locBeforeReset = firstSession.LocalizationApplicator.ApplyCount;

            await firstSession.Context.SendCommandAsync(new ResetAllSettingsCommand(new EmptyCommandInput(), "req-reset"));

            var resetEvent = Assert.Single(resetEvents);
            Assert.Equal("All", resetEvent.Section);
            Assert.True(resetEvent.EngineApplied);
            Assert.Equal(1f, resetEvent.View.MasterVolume);
            Assert.False(resetEvent.View.Fullscreen);
            Assert.Equal(audioBeforeReset + 1, firstSession.AudioApplicator.ApplyCount);
            Assert.Equal(graphicsBeforeReset + 1, firstSession.GraphicsApplicator.ApplyCount);
            Assert.Equal(locBeforeReset + 1, firstSession.LocalizationApplicator.ApplyCount);
        }

        // 新会话使用同一仓储初始化：上次 SaveAll 持久化的数据完整恢复
        await using var reloadedSession = await SettingsClosedLoopFixture.CreateAsync(repository: repository);
        var reloaded = await reloadedSession.Context.SendQueryAsync(new GetCurrentSettingsQuery());
        Assert.Equal(0.25f, reloaded.MasterVolume);
        Assert.Equal(1600, reloaded.ResolutionWidth);
        Assert.Equal(900, reloaded.ResolutionHeight);
        Assert.True(reloaded.Fullscreen);
        Assert.Equal("eng", reloaded.Language);
    }

    private sealed class SettingsClosedLoopFixture : IAsyncDisposable
    {
        private SettingsClosedLoopFixture(
            ResearchArchitecture architecture,
            ChannelEventBus eventBus,
            RecordingApplicator<AudioSettings> audioApplicator,
            RecordingApplicator<GraphicsSettings> graphicsApplicator,
            RecordingApplicator<LocalizationSettings> localizationApplicator)
        {
            Architecture = architecture;
            EventBus = eventBus;
            AudioApplicator = audioApplicator;
            GraphicsApplicator = graphicsApplicator;
            LocalizationApplicator = localizationApplicator;
        }

        public ResearchArchitecture Architecture { get; }

        public ChannelEventBus EventBus { get; }

        public RecordingApplicator<AudioSettings> AudioApplicator { get; }

        public RecordingApplicator<GraphicsSettings> GraphicsApplicator { get; }

        public RecordingApplicator<LocalizationSettings> LocalizationApplicator { get; }

        public GFramework.Core.Abstractions.Architectures.IArchitectureContext Context => Architecture.Context;

        public static async Task<SettingsClosedLoopFixture> CreateAsync(
            bool audioApplyFails = false,
            InMemorySettingsRepository? repository = null,
            Func<ILogger>? traceLoggerFactory = null)
        {
            var repo = repository ?? new InMemorySettingsRepository();
            var model = new SettingsModel<ISettingsDataRepository>(new SettingDataLocationProvider(), repo);
            var audioApp = new RecordingApplicator<AudioSettings>(model, audioApplyFails ? "audio bus unavailable" : null);
            var graphicsApp = new RecordingApplicator<GraphicsSettings>(model, null);
            var localizationApp = new RecordingApplicator<LocalizationSettings>(model, null);

            model.RegisterApplicator(audioApp);
            model.RegisterApplicator(graphicsApp);
            model.RegisterApplicator(localizationApp);

            var bus = new ChannelEventBus();
            var arch = ResearchArchitecture.Create(
                a =>
                {
                    a.RegisterUtility<ISettingsDataRepository>(repo);
                    a.RegisterUtility(new SettingsOperationGate());
                    a.RegisterModel<ISettingsModel>(model);
                    a.RegisterSystem(new SettingsOrchestrationSystem());
                },
                services => services.AddExecutionPipeline(bus, traceLoggerFactory));

            arch.Initialize();
            await model.InitializeAsync().ConfigureAwait(false);
            return new SettingsClosedLoopFixture(arch, bus, audioApp, graphicsApp, localizationApp);
        }

        public async ValueTask DisposeAsync()
        {
            await Architecture.DestroyAsync().ConfigureAwait(false);
            EventBus.ClearChannels();
        }
    }

    private sealed class RecordingApplicator<TData>(
        ISettingsModel model,
        string? failureMessage) : IResetApplyAbleSettings
        where TData : class, ISettingsData, new()
    {
        public int ApplyCount { get; private set; }

        public ISettingsData Data => model.GetData<TData>();

        public Type DataType => typeof(TData);

        public Task ApplyAsync()
        {
            ApplyCount++;
            return failureMessage is not null
                ? Task.FromException(new InvalidOperationException(failureMessage))
                : Task.CompletedTask;
        }

        public void Reset() => model.GetData<TData>().Reset();
    }

    private sealed class InMemorySettingsRepository : ISettingsDataRepository
    {
        private readonly Dictionary<string, object> _store = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Type> _registeredTypes = new(StringComparer.Ordinal);

        public void RegisterDataType(IDataLocation location, Type dataType) =>
            _registeredTypes[location.Key] = dataType;

        public Task<IDictionary<string, IData>> LoadAllAsync()
        {
            IDictionary<string, IData> result = new Dictionary<string, IData>(StringComparer.Ordinal);
            foreach (var (key, value) in _store)
            {
                if (CloneDynamic(value) is IData data)
                {
                    result[key] = data;
                }
            }

            return Task.FromResult(result);
        }

        public bool Exists(IDataLocation location) => _store.ContainsKey(location.Key);

        public Task<bool> ExistsAsync(IDataLocation location) => Task.FromResult(Exists(location));

        public T Load<T>(IDataLocation location) where T : class, IData, new()
        {
            if (!_store.TryGetValue(location.Key, out var value))
            {
                return new T();
            }

            return CloneSetting((T)value);
        }

        public Task<T> LoadAsync<T>(IDataLocation location) where T : class, IData, new() =>
            Task.FromResult(Load<T>(location));

        public void Save<T>(IDataLocation location, T data) where T : class, IData =>
            _store[location.Key] = CloneSetting(data);

        public Task SaveAsync<T>(IDataLocation location, T data) where T : class, IData
        {
            Save(location, data);
            return Task.CompletedTask;
        }

        public void SaveAll(IEnumerable<(IDataLocation location, IData data)> items)
        {
            foreach (var (location, data) in items)
            {
                _store[location.Key] = CloneDynamic(data);
            }
        }

        public Task SaveAllAsync(IEnumerable<(IDataLocation location, IData data)> items)
        {
            SaveAll(items);
            return Task.CompletedTask;
        }

        public void Delete(IDataLocation location) => _store.Remove(location.Key);

        public Task DeleteAsync(IDataLocation location)
        {
            Delete(location);
            return Task.CompletedTask;
        }

        private static T CloneSetting<T>(T source) where T : class => (T)CloneDynamic(source);

        private static object CloneDynamic(object source) => source switch
        {
            AudioSettings a => new AudioSettings
            {
                MasterVolume = a.MasterVolume,
                BgmVolume = a.BgmVolume,
                SfxVolume = a.SfxVolume
            },
            GraphicsSettings g => new GraphicsSettings
            {
                Fullscreen = g.Fullscreen,
                ResolutionWidth = g.ResolutionWidth,
                ResolutionHeight = g.ResolutionHeight
            },
            LocalizationSettings l => new LocalizationSettings { Language = l.Language },
            _ => source
        };
    }

    private sealed class RecordingConsoleOutput : IConsoleOutput
    {
        public List<string> Lines { get; } = [];

        public void WriteLine(string text) => Lines.Add(text);

        public void WriteError(string text) => Lines.Add($"ERR:{text}");

        public void Clear() => Lines.Clear();
    }

    private sealed class CaptureAppender(List<LogEntry> entries) : ILogAppender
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
