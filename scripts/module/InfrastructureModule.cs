using Bladesmith2048.scripts.core.scene;
using Bladesmith2048.scripts.core.ui;
using Bladesmith2048.scripts.framework.localization;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;
using GFramework.Game.Setting;

namespace Bladesmith2048.scripts.module;

/// <summary>
///     平台与框架基础设施模块：安装路由、本地化与设置应用框架服务。
/// </summary>
/// <remarks>
///     位于 <see cref="ConfigModule" /> 之后、<see cref="ModelModule" /> 之前，
///     确保模块安装顺序严格单调向前，不再把平台服务混入业务 <see cref="SystemModule" />。
/// </remarks>
public sealed class InfrastructureModule : IArchitectureModule
{
    public void Install(IArchitecture architecture)
    {
        architecture.RegisterSystem(new UiRouter());
        architecture.RegisterSystem(new SceneRouter());
        architecture.RegisterSystem(new SettingsSystem());

        architecture.RegisterSystem(new LocalizationManager(new LocalizationConfig
        {
            DefaultLanguage = "zhs",
            FallbackLanguage = "eng",
            LocalizationPath = LocalizationPathResolver.Resolve()
        }));
    }
}
