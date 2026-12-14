using Bladesmith2048.scripts.cqrs.setting.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     切换语言入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class ChangeLanguageCommand(ChangeLanguageCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<ChangeLanguageCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly ChangeLanguageCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["language"] = _input.Language };

    protected override Task OnExecuteAsync(ChangeLanguageCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.ChangeLanguageAsync(input.Language, RequestId);
}
