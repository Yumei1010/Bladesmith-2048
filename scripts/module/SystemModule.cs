using Bladesmith2048.scripts.system.chessboard;
using Bladesmith2048.scripts.system.console;
using Bladesmith2048.scripts.system.setting;
using Bladesmith2048.scripts.system.ui;
using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.module;

/// <summary>
///     业务系统模块：注册业务编排 System、展示导航协调器与开发控制台服务；
///     纯领域算法位于 <c>scripts/domain/</c>，不注册为 System。
/// </summary>
public class SystemModule : IArchitectureModule
{
    public void Install(IArchitecture architecture)
    {
        architecture.RegisterSystem(new ConsoleCommandSystem());
        architecture.RegisterSystem(new MainPageNavigationSystem());
        architecture.RegisterSystem(new SettingsOrchestrationSystem());

        architecture.RegisterSystem(new ChessboardMoveSystem());
        architecture.RegisterSystem(new ChessboardStartSystem());
    }
}
