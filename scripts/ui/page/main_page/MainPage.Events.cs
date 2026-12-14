using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.main_page.events;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.godot;
using GFramework.Godot.Extensions;

namespace Bladesmith2048.scripts.ui.page.main_page;

public partial class MainPage
{
    /// <summary>订阅主页面展示分区变更事件：驱动取景框平移到目标房间锚点，退树自动解绑防泄漏。</summary>
    private void RegisterEvents(int session)
    {
        this.RegisterEvent(
                ChannelConstants.Ui,
                (MainPageSectionChangedEvent e) =>
                    MainThread.PostIfValid(this, () => _pageSessionId == session, () => MoveCameraToSection(e.Section)))
            .UnRegisterWhenNodeExitTree(this);
    }
}
