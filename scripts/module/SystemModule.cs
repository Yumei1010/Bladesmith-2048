using Bladesmith2048.scripts.system.chessboard;
using Bladesmith2048.scripts.system.console;
using GFramework.Core.Abstractions.Architectures;

namespace Bladesmith2048.scripts.module;

/// <summary>
///     业务系统模块：注册业务编排 System 与开发控制台服务；
///     纯领域算法位于 <c>scripts/domain/</c>，不注册为 System。
/// </summary>
public class SystemModule : IArchitectureModule
{
    public void Install(IArchitecture architecture)
    {
        architecture.RegisterSystem(new ConsoleCommandSystem());

        architecture.RegisterSystem(new ChessboardMoveSystem());
        architecture.RegisterSystem(new ChessboardStartSystem());
    }
}
