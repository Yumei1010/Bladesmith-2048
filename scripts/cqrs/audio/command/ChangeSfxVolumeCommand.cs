using Bladesmith2048.scripts.cqrs.audio.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.audio.command;

/// <summary>
///     改 SFX 音量入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class ChangeSfxVolumeCommand(ChangeSfxVolumeCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<ChangeSfxVolumeCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly ChangeSfxVolumeCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["volume"] = _input.Volume };

    protected override Task OnExecuteAsync(ChangeSfxVolumeCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.ChangeSfxVolumeAsync(input.Volume, RequestId);
}
