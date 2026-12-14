using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.setting;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     保存设置入口命令：纯路由转发至 <see cref="SettingsOrchestrationSystem" />。
/// </summary>
/// <remarks>退出时由 GameEntryPoint._ExitTree 触发。</remarks>
public sealed class SaveSettingsCommand(string? requestId = null)
    : AbstractAsyncCommand, IIdentifiableRequest
{
    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    protected override Task OnExecuteAsync() =>
        this.GetSystem<SettingsOrchestrationSystem>()!.SaveAllAsync(RequestId);
}
