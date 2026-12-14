using System.Threading;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.audio.command;
using Bladesmith2048.scripts.cqrs.graphics.command;
using Bladesmith2048.scripts.cqrs.setting.command;
using Bladesmith2048.scripts.cqrs.setting.events;
using Bladesmith2048.scripts.cqrs.setting.query;
using Bladesmith2048.scripts.cqrs.setting.query.result;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.setting;
using GFramework.Core.Systems;
using GFramework.Game.Abstractions.Setting.Data;

namespace Bladesmith2048.scripts.system.setting;

/// <summary>
///     设置域业务编排系统：在 <see cref="SettingsOperationGate" /> 内串行完成校验、原子写、
///     可观测引擎应用、版本递增与事件发布；零 Model 直访，不持有第二份业务状态。
/// </summary>
public sealed class SettingsOrchestrationSystem : AbstractSystem
{
    private const float VolumeTolerance = 1e-6f;
    private SettingsOperationGate _gate = null!;
    private long _stateVersion;

    protected override void OnInit()
    {
        _gate = this.GetUtility<SettingsOperationGate>() ?? new SettingsOperationGate();
    }

    public Task RequestSnapshotAsync(string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return _gate.ExecuteAsync(
            async _ =>
            {
                var view = await ReadVersionedViewAsync().ConfigureAwait(false);
                PublishSnapshotReady(effectiveRequestId, view);
                PublishResult(
                    effectiveRequestId,
                    nameof(RequestSettingsSnapshotCommand),
                    OperationOutcome.Applied,
                    null,
                    modelUpdated: false,
                    engineApplied: true);
            },
            cancellationToken);
    }

    public Task ChangeMasterVolumeAsync(float volume, string? requestId = null, CancellationToken cancellationToken = default) =>
        ChangeVolumeAsync(
            nameof(ChangeMasterVolumeCommand),
            volume,
            static v => v.MasterVolume,
            v => new WriteAudioSettingsCommand { MasterVolume = v },
            requestId,
            cancellationToken);

    public Task ChangeBgmVolumeAsync(float volume, string? requestId = null, CancellationToken cancellationToken = default) =>
        ChangeVolumeAsync(
            nameof(ChangeBgmVolumeCommand),
            volume,
            static v => v.BgmVolume,
            v => new WriteAudioSettingsCommand { BgmVolume = v },
            requestId,
            cancellationToken);

    public Task ChangeSfxVolumeAsync(float volume, string? requestId = null, CancellationToken cancellationToken = default) =>
        ChangeVolumeAsync(
            nameof(ChangeSfxVolumeCommand),
            volume,
            static v => v.SfxVolume,
            v => new WriteAudioSettingsCommand { SfxVolume = v },
            requestId,
            cancellationToken);

    public Task SetFullscreenAsync(bool fullscreen, string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return ExecuteMutationAsync(
            effectiveRequestId,
            nameof(SetFullscreenCommand),
            "Graphics",
            typeof(GraphicsSettings),
            before => before.Fullscreen == fullscreen,
            () => this.SendCommandAsync(new WriteGraphicsSettingsCommand { Fullscreen = fullscreen }),
            cancellationToken);
    }

    public Task ChangeResolutionAsync(int width, int height, string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        if (width is < 320 or > 7680 || height is < 240 or > 4320)
        {
            PublishResult(
                effectiveRequestId,
                nameof(ChangeResolutionCommand),
                OperationOutcome.Rejected,
                "InvalidResolution",
                modelUpdated: false,
                engineApplied: false);
            return Task.CompletedTask;
        }

        return ExecuteMutationAsync(
            effectiveRequestId,
            nameof(ChangeResolutionCommand),
            "Graphics",
            typeof(GraphicsSettings),
            before => before.ResolutionWidth == width && before.ResolutionHeight == height,
            () => this.SendCommandAsync(new WriteGraphicsSettingsCommand
            {
                ResolutionWidth = width,
                ResolutionHeight = height
            }),
            cancellationToken);
    }

    public Task ChangeLanguageAsync(string language, string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        if (string.IsNullOrWhiteSpace(language))
        {
            PublishResult(
                effectiveRequestId,
                nameof(ChangeLanguageCommand),
                OperationOutcome.Rejected,
                "InvalidLanguage",
                modelUpdated: false,
                engineApplied: false);
            return Task.CompletedTask;
        }

        var normalized = language.Trim();
        return ExecuteMutationAsync(
            effectiveRequestId,
            nameof(ChangeLanguageCommand),
            "Localization",
            typeof(LocalizationSettings),
            before => string.Equals(before.Language, normalized, StringComparison.Ordinal),
            () => this.SendCommandAsync(new WriteLocalizationSettingsCommand { Language = normalized }),
            cancellationToken);
    }

    public Task ResetAllAsync(string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return ExecuteMutationAsync(
            effectiveRequestId,
            nameof(ResetAllSettingsCommand),
            "All",
            dataType: null,
            isNoChange: static _ => false,
            writeAction: () => this.SendCommandAsync(new ResetSettingsDataCommand()),
            cancellationToken);
    }

    public Task SaveAllAsync(string? requestId = null, CancellationToken cancellationToken = default)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        return SaveGatedAsync(effectiveRequestId, cancellationToken);
    }

    private Task ChangeVolumeAsync(
        string operation,
        float volume,
        Func<SettingsView, float> selector,
        Func<float, WriteAudioSettingsCommand> commandFactory,
        string? requestId,
        CancellationToken cancellationToken)
    {
        var effectiveRequestId = ResolveRequestId(requestId);
        if (!float.IsFinite(volume) || volume is < 0f or > 1f)
        {
            PublishResult(
                effectiveRequestId,
                operation,
                OperationOutcome.Rejected,
                "InvalidVolume",
                modelUpdated: false,
                engineApplied: false);
            return Task.CompletedTask;
        }

        return ExecuteMutationAsync(
            effectiveRequestId,
            operation,
            "Audio",
            typeof(AudioSettings),
            before => MathF.Abs(selector(before) - volume) <= VolumeTolerance,
            () => this.SendCommandAsync(commandFactory(volume)),
            cancellationToken);
    }

    private async Task ExecuteMutationAsync(
        string requestId,
        string operation,
        string section,
        Type? dataType,
        Func<SettingsView, bool> isNoChange,
        Func<Task> writeAction,
        CancellationToken cancellationToken)
    {
        try
        {
            await _gate.ExecuteAsync(
                async _ =>
                {
                    var before = await ReadVersionedViewAsync().ConfigureAwait(false);
                    if (isNoChange(before))
                    {
                        PublishResult(
                            requestId,
                            operation,
                            OperationOutcome.NoChange,
                            "Unchanged",
                            modelUpdated: false,
                            engineApplied: true);
                        return;
                    }

                    await writeAction().ConfigureAwait(false);
                    var apply = await this.SendCommandAsync(new ApplySettingsSectionCommand(dataType))
                        .ConfigureAwait(false);

                    _stateVersion++;
                    var after = await ReadVersionedViewAsync().ConfigureAwait(false);

                    PublishChanged(requestId, section, before, after, apply.Succeeded, apply.Error);
                    PublishResult(
                        requestId,
                        operation,
                        apply.Succeeded ? OperationOutcome.Applied : OperationOutcome.Failed,
                        apply.Succeeded ? null : "ApplyFailed",
                        modelUpdated: true,
                        engineApplied: apply.Succeeded);
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            PublishResult(
                requestId,
                operation,
                OperationOutcome.Canceled,
                "Canceled",
                modelUpdated: false,
                engineApplied: false);
            throw;
        }
    }

    private async Task SaveGatedAsync(string requestId, CancellationToken cancellationToken)
    {
        try
        {
            await _gate.ExecuteAsync(
                async _ =>
                {
                    try
                    {
                        await this.SendCommandAsync(new PersistSettingsCommand()).ConfigureAwait(false);
                        PublishResult(
                            requestId,
                            nameof(SaveSettingsCommand),
                            OperationOutcome.Applied,
                            null,
                            modelUpdated: false,
                            engineApplied: true);
                    }
                    catch
                    {
                        PublishResult(
                            requestId,
                            nameof(SaveSettingsCommand),
                            OperationOutcome.Failed,
                            "SaveFailed",
                            modelUpdated: false,
                            engineApplied: false);
                        throw;
                    }
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            PublishResult(
                requestId,
                nameof(SaveSettingsCommand),
                OperationOutcome.Canceled,
                "Canceled",
                modelUpdated: false,
                engineApplied: false);
            throw;
        }
    }

    private async Task<SettingsView> ReadVersionedViewAsync()
    {
        var raw = await this.SendQueryAsync(new GetCurrentSettingsQuery()).ConfigureAwait(false);
        return raw with { StateVersion = _stateVersion };
    }

    private void PublishSnapshotReady(string requestId, SettingsView view)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Ui, new SettingsSnapshotReadyEvent
        {
            RequestId = requestId,
            StateVersion = view.StateVersion,
            View = view
        });
    }

    private void PublishChanged(
        string requestId,
        string section,
        SettingsView before,
        SettingsView after,
        bool engineApplied,
        string? applyError)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Ui, new SettingsChangedEvent
        {
            RequestId = requestId,
            Section = section,
            PreviousView = before,
            View = after,
            EngineApplied = engineApplied,
            ApplyError = applyError
        });
    }

    private void PublishResult(
        string requestId,
        string operation,
        OperationOutcome outcome,
        string? reason,
        bool modelUpdated,
        bool engineApplied)
    {
        if (Context is null)
        {
            return;
        }

        this.SendEvent(ChannelConstants.Ui, new SettingsRequestResultEvent
        {
            RequestId = requestId,
            Operation = operation,
            Outcome = outcome,
            Reason = reason,
            ModelUpdated = modelUpdated,
            EngineApplied = engineApplied
        });
    }

    private static string ResolveRequestId(string? requestId) =>
        !string.IsNullOrWhiteSpace(requestId)
            ? requestId
            : ExecutionTraceScope.CurrentRequestId ?? ExecutionTraceScope.NewRequestId();
}
