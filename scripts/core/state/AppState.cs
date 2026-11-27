using GFramework.Core.Abstractions.State;
using GFramework.Core.State;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using Bladesmith2048.scripts.cqrs.chessboard.command;
using Bladesmith2048.scripts.enums.ui;

namespace Bladesmith2048.scripts.core.state;

/// <summary>
///     应用默认状态：开一局棋盘，清空 UI 与场景后推入起始页面。
/// </summary>
/// <remarks>
///     <para>开局是标准 CQRS 写操作，由本状态在进场时发一次 <see cref="NewGameCommand" />。</para>
///     <para>不能加 <c>ConfigureAwait(false)</c>：<c>PushAsync</c> 会实例化页面节点，续体必须留在主线程。</para>
/// </remarks>
public class AppState : AsyncContextAwareStateBase
{
    public override async Task OnEnterAsync(IState? from)
    {
        // 开局：命令负责清盘/掷块/落库/通知，这里只发起
        await this.SendCommandAsync(new NewGameCommand());

        var uiRouter = this.GetSystem<IUiRouter>()!;
        await uiRouter.ClearAsync();
        await this.GetSystem<ISceneRouter>()!.ClearAsync();

        // 起始页面：主页面（以撒式大背景容器，标题菜单作为其实例）
        await uiRouter.PushAsync(UiKey.MainPage.ToString());

    }

    /// <inheritdoc />
    public override Task<bool> CanTransitionToAsync(IState target) => Task.FromResult(true);
}
