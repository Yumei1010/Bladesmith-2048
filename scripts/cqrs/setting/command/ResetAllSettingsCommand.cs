using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     恢复默认设置入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class ResetAllSettingsCommand(EmptyCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<EmptyCommandInput>(input), IIdentifiableRequest
{
    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    protected override Task OnExecuteAsync(EmptyCommandInput input) =>
        this.GetSystem<SettingsOrchestrationSystem>()!.ResetAllAsync(RequestId);
}
