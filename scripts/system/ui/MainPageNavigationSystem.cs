using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.main_page.events;
using Bladesmith2048.scripts.enums.ui;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using GFramework.Core.Systems;

namespace Bladesmith2048.scripts.system.ui;

/// <summary>
///     主页面轻量展示导航系统：不持有任何 Godot 节点，仅维护当前目标分区并发布导航事件。
/// </summary>
public sealed class MainPageNavigationSystem : AbstractSystem
{
    public MainPageSection CurrentSection { get; private set; } = MainPageSection.Title;

    protected override void OnInit()
    {
        CurrentSection = MainPageSection.Title;
    }

    /// <summary>切换当前展示分区并在 <see cref="ChannelConstants.Ui" /> 频段发布变更事件。</summary>
    public void Navigate(MainPageSection section, string? requestId = null)
    {
        if (!Enum.IsDefined(section))
        {
            throw new ArgumentOutOfRangeException(nameof(section), section, "Unknown main page section.");
        }

        var previous = CurrentSection;
        CurrentSection = section;

        if (Context is null)
        {
            return;
        }

        var effectiveRequestId = !string.IsNullOrWhiteSpace(requestId)
            ? requestId
            : ExecutionTraceScope.CurrentRequestId ?? ExecutionTraceScope.NewRequestId();

        this.SendEvent(ChannelConstants.Ui, new MainPageSectionChangedEvent
        {
            Section = section,
            PreviousSection = previous,
            RequestId = effectiveRequestId
        });
    }
}
