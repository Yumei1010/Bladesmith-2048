using Bladesmith2048.scripts.enums.ui;
using GFramework.Cqrs.Abstractions.Cqrs.Command;

namespace Bladesmith2048.scripts.cqrs.main_page.command.input;

/// <summary>主页面分区导航命令入参。</summary>
public sealed class NavigateMainPageSectionCommandInput : ICommandInput
{
    /// <summary>目标展示分区。</summary>
    public MainPageSection Section { get; set; }
}
