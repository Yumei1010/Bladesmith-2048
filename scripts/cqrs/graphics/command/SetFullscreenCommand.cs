using Bladesmith2048.scripts.cqrs.graphics.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.graphics.command;

/// <summary>
///     设置全屏入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class SetFullscreenCommand(SetFullscreenCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<SetFullscreenCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly SetFullscreenCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["fullscreen"] = _input.Fullscreen };

    protected override Task OnExecuteAsync(SetFullscreenCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.SetFullscreenAsync(input.Fullscreen, RequestId);
}
