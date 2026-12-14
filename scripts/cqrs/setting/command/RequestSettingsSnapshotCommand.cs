using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     请求当前设置一致快照：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
public sealed class RequestSettingsSnapshotCommand(string? requestId = null)
    : AbstractAsyncCommand, IIdentifiableRequest
{
    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    protected override Task OnExecuteAsync() =>
        this.GetSystem<SettingsOrchestrationSystem>()!.RequestSnapshotAsync(RequestId);
}
