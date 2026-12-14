#pragma warning disable MA0048 // 测试夹具：文件内组织最小日志捕获器
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bladesmith2048.scripts.constants;
using Bladesmith2048.scripts.cqrs.main_page.command;
using Bladesmith2048.scripts.cqrs.main_page.command.input;
using Bladesmith2048.scripts.cqrs.main_page.events;
using Bladesmith2048.scripts.enums.ui;
using Bladesmith2048.scripts.framework.events;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.framework.logging;
using Bladesmith2048.scripts.system.ui;
using Bladesmith2048.Tests.research.cqrs;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Extensions;

namespace Bladesmith2048.Tests;

/// <summary>
///     主页面展示导航通道测试：验证无 Godot 节点的导航协调系统、UI 频段事件发布、
///     往返切换与 Trace 摘要记录。
/// </summary>
[Collection(CqrsResearchCollection.CollectionName)]
public sealed class MainPageNavigationTests
{
    [Fact]
    public async Task NavigateMainPageSection_在Ui频段发布分区变更事件并支持往返切换()
    {
        var entries = new List<LogEntry>();
        using var logProvider = new SessionFileLoggerFactoryProvider(new CaptureAppender(entries))
        {
            MinLevel = LogLevel.Trace
        };
        var traceLogger = logProvider.CreateLogger(ExecutionTraceScope.TraceLoggerCategory);

        var bus = new ChannelEventBus();
        var arch = ResearchArchitecture.Create(
            static a => a.RegisterSystem(new MainPageNavigationSystem()),
            services => services.AddExecutionPipeline(bus, () => traceLogger));

        arch.Initialize();
        try
        {
            var received = new List<MainPageSectionChangedEvent>();
            bus.RegisterOnChannel<MainPageSectionChangedEvent>(ChannelConstants.Ui, received.Add);

            var nav = arch.Context.GetSystem<MainPageNavigationSystem>()!;
            Assert.Equal(MainPageSection.Title, nav.CurrentSection);

            await arch.Context.SendCommandAsync(new NavigateMainPageSectionCommand(
                new NavigateMainPageSectionCommandInput { Section = MainPageSection.Saved },
                "req-nav-1"));
            await arch.Context.SendCommandAsync(new NavigateMainPageSectionCommand(
                new NavigateMainPageSectionCommandInput { Section = MainPageSection.Collection },
                "req-nav-2"));
            await arch.Context.SendCommandAsync(new NavigateMainPageSectionCommand(
                new NavigateMainPageSectionCommandInput { Section = MainPageSection.Option },
                "req-nav-3"));
            await arch.Context.SendCommandAsync(new NavigateMainPageSectionCommand(
                new NavigateMainPageSectionCommandInput { Section = MainPageSection.Title },
                "req-nav-4"));

            Assert.Equal(MainPageSection.Title, nav.CurrentSection);
            Assert.Equal(4, received.Count);

            AssertTransition(received[0], MainPageSection.Title, MainPageSection.Saved, "req-nav-1");
            AssertTransition(received[1], MainPageSection.Saved, MainPageSection.Collection, "req-nav-2");
            AssertTransition(received[2], MainPageSection.Collection, MainPageSection.Option, "req-nav-3");
            AssertTransition(received[3], MainPageSection.Option, MainPageSection.Title, "req-nav-4");

            var firstStarted = entries.First(static e =>
                Equals(e.GetAllProperties()["requestId"], "req-nav-1") &&
                Equals(e.GetAllProperties()["phase"], "started"));
            Assert.Equal(nameof(NavigateMainPageSectionCommand), firstStarted.GetAllProperties()["operation"]);
            Assert.Equal("Saved", firstStarted.GetAllProperties()["section"]);
        }
        finally
        {
            await arch.DestroyAsync();
            bus.ClearChannels();
        }
    }

    [Fact]
    public async Task NavigateMainPageSection_非法分区值拒绝且不发布事件()
    {
        var bus = new ChannelEventBus();
        var arch = ResearchArchitecture.Create(
            static a => a.RegisterSystem(new MainPageNavigationSystem()),
            services => services.AddExecutionPipeline(bus));

        arch.Initialize();
        try
        {
            var received = new List<MainPageSectionChangedEvent>();
            bus.RegisterOnChannel<MainPageSectionChangedEvent>(ChannelConstants.Ui, received.Add);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                arch.Context.SendCommandAsync(new NavigateMainPageSectionCommand(
                    new NavigateMainPageSectionCommandInput { Section = (MainPageSection)999 },
                    "req-nav-bad")));

            var nav = arch.Context.GetSystem<MainPageNavigationSystem>()!;
            Assert.Equal(MainPageSection.Title, nav.CurrentSection);
            Assert.Empty(received);
        }
        finally
        {
            await arch.DestroyAsync();
            bus.ClearChannels();
        }
    }

    private static void AssertTransition(
        MainPageSectionChangedEvent actual,
        MainPageSection expectedPrevious,
        MainPageSection expectedCurrent,
        string expectedRequestId)
    {
        Assert.Equal(expectedPrevious, actual.PreviousSection);
        Assert.Equal(expectedCurrent, actual.Section);
        Assert.Equal(expectedRequestId, actual.RequestId);
    }

    private sealed class CaptureAppender(List<LogEntry> entries) : ILogAppender
    {
        private readonly Lock _lock = new();

        public void Append(LogEntry entry)
        {
            lock (_lock)
            {
                entries.Add(entry);
            }
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}
