using Bladesmith2048.scripts.cqrs.graphics.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.graphics.command;

/// <summary>
///     改分辨率入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class ChangeResolutionCommand(ChangeResolutionCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<ChangeResolutionCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly ChangeResolutionCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["width"] = _input.Width,
            ["height"] = _input.Height
        };

    protected override Task OnExecuteAsync(ChangeResolutionCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.ChangeResolutionAsync(input.Width, input.Height, RequestId);
}
