using Bladesmith2048.scripts.cqrs.main_page.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.ui;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.main_page.command;

/// <summary>
///     主页面展示分区导航入口命令：纯路由转发至 <see cref="MainPageNavigationSystem" />。
/// </summary>
public sealed class NavigateMainPageSectionCommand(
    NavigateMainPageSectionCommandInput input,
    string? requestId = null)
    : AbstractAsyncCommand<NavigateMainPageSectionCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly NavigateMainPageSectionCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["section"] = _input.Section.ToString() };

    protected override Task OnExecuteAsync(NavigateMainPageSectionCommandInput input)
    {
        this.GetSystem<MainPageNavigationSystem>()!.Navigate(input.Section, RequestId);
        return Task.CompletedTask;
    }
}
