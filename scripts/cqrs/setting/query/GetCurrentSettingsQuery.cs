using GFramework.Core.Command;
using GFramework.Core.Query;
using GFramework.Game.Abstractions.Setting;
using Bladesmith2048.scripts.cqrs.setting.query.result;

namespace Bladesmith2048.scripts.cqrs.setting.query;

/// <summary>
///     查询当前设置快照（音频音量、图形、语言）。
/// </summary>
public sealed class GetCurrentSettingsQuery : AbstractAsyncQuery<SettingsView>
{
    protected override Task<SettingsView> OnDoAsync() =>
        Task.FromResult(SettingsView.From(this.GetModel<ISettingsModel>()!));
}
