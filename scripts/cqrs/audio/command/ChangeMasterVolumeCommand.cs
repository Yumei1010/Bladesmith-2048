using Bladesmith2048.scripts.cqrs.audio.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.audio.command;

/// <summary>
///     改主音量入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class ChangeMasterVolumeCommand(ChangeMasterVolumeCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<ChangeMasterVolumeCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly ChangeMasterVolumeCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["volume"] = _input.Volume };

    protected override Task OnExecuteAsync(ChangeMasterVolumeCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.ChangeMasterVolumeAsync(input.Volume, RequestId);
}
