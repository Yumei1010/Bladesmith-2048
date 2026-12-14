using Godot;
using GFramework.Godot.SourceGenerators.Abstractions;
using Bladesmith2048.global;

namespace Bladesmith2048.scripts.ui.page.main_page;

public partial class MainPage
{
    [GetNode] private Panel BackgroundPanel = null!;

    /// <summary>主视图锚点（菜单按钮行所在）。房间位置随时可调：代码只读锚点坐标，不硬编码。</summary>
    [GetNode] private Node2D TitleMenuNode = null!;
    [GetNode] private Node2D CollectionMenuNode = null!;
    [GetNode] private Node2D SavedMenuNode = null!;
    [GetNode] private Node2D OptionMenuNode = null!;

    /// <summary>摄像机父节点：代码只移动它，镜头随之走（平滑/限位归 Camera2D）。</summary>
    [GetNode] private Node2D Player = null!;

    private async Task ReadyAsync(int session)
    {
        try
        {
            await GameEntryPoint.Architecture.WaitUntilReadyAsync();

            // 交回主线程再碰节点（await 之后可能已在池线程）
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _pageSessionId != session)
            {
                return;
            }

            _log.Debug("MainPage initialized.");
        }
        catch (Exception ex)
        {
            _log.Error("MainPage initialization failed.", ex);
        }
    }
}
