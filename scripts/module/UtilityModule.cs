using GFramework.Core.Abstractions.Architectures;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Godot.Scene;
using GFramework.Godot.Storage;
using GFramework.Godot.UI;
using Bladesmith2048.scripts.component.input_rebind;
using Bladesmith2048.scripts.framework.input;
using Bladesmith2048.scripts.framework.random;
using Bladesmith2048.scripts.model.chessboard;
using Bladesmith2048.scripts.model.setting;

namespace Bladesmith2048.scripts.module;

/// <summary>
///     注册注册表、序列化、存储与设置仓储。
/// </summary>
/// <remarks>必须最先安装：ModelModule 依赖这里的 ISettingsDataRepository。</remarks>
public class UtilityModule : IArchitectureModule
{
    public void Install(IArchitecture architecture)
    {
        // 全局随机源：需要可复现时由调试命令 Reseed
        architecture.RegisterUtility(new GameRandom());

        // 聚合执行门：先于业务 System 注册，保证棋盘与设置链路各自严格串行
        architecture.RegisterUtility(new ChessboardOperationGate());
        architecture.RegisterUtility(new SettingsOperationGate());

        var inputDeviceService = new InputDeviceService();
        architecture.RegisterUtility(inputDeviceService);

        // 复用设备服务的绑定存储；动作发现在框架侧完成（InputMap 非 ui_ 动作），服务持只读复制。
        // 提交器用定向实现：只替换受影响动作的受影响设备组，
        // 不得用默认的内存快照合并器（全量 Import 会重建无关动作的原始事件）。
        architecture.RegisterUtility(new InputRebindService(
            inputDeviceService.BindingStore,
            EnumerateRebindableActions(),
            new GodotInputBindingCommitter()));

        architecture.RegisterUtility(new GodotUiRegistry());
        architecture.RegisterUtility(new GodotSceneRegistry());
        architecture.RegisterUtility(new GodotUiFactory());

        var jsonSerializer = new JsonSerializer();
        architecture.RegisterUtility(jsonSerializer);

        var storage = new GodotFileStorage(jsonSerializer);
        architecture.RegisterUtility(storage);

        architecture.RegisterUtility(new UnifiedSettingsDataRepository(storage, jsonSerializer,
            new DataRepositoryOptions
            {
                BasePath = ProjectSettings.GetSetting("application/config/save/setting_path").AsString(),
                AutoBackup = true
            }));
    }

    /// <summary>
    ///     从 InputMap 收集参与改键的动作（排除引擎内置的 ui_ 前缀）。
    /// </summary>
    /// <remarks>动作发现在框架接线侧完成；改键服务只持只读复制，不再隐式读 InputMap。</remarks>
    private static List<string> EnumerateRebindableActions()
    {
        return InputMap.GetActions()
            .Select(static action => action.ToString())
            .Where(static name => !name.StartsWith("ui_", StringComparison.Ordinal))
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToList();
    }
}
