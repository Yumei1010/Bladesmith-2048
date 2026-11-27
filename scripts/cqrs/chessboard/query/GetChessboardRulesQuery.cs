using GFramework.Core.Query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query;

/// <summary>
///     读当前规则与剩余次数：控制台的 <c>rules current</c> 用，避免直接读模型。
/// </summary>
public sealed class GetChessboardRulesQuery : AbstractAsyncQuery<ChessboardRulesView>
{
    protected override Task<ChessboardRulesView> OnDoAsync()
    {
        var model = this.GetModel<ChessboardModel>()!;
        return Task.FromResult(new ChessboardRulesView
        {
            ProfileId = model.Profile.Id,
            Remaining = model.Remaining
        });
    }
}
