using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.cqrs.main_page.events;

/// <summary>
///     主页面目标展示分区已变更事件：供容器页（MainPage）订阅并驱动镜头平移到对应锚点。
/// </summary>
public sealed class MainPageSectionChangedEvent
{
    public required MainPageSection Section { get; init; }

    public required MainPageSection PreviousSection { get; init; }

    public required string RequestId { get; init; }
}
