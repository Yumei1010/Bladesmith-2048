using GFramework.Core.Query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query;

/// <summary>
///     读整盘块与当前预设：供命令做域内计算（合并、生成、次数判定）。
/// </summary>
/// <remarks>必须是异步查询：Godot 侧禁止同步 CQRS 入口。</remarks>
public sealed class GetChessboardTilesQuery : AbstractAsyncQuery<ChessboardTilesView>
{
    protected override Task<ChessboardTilesView> OnDoAsync() =>
        Task.FromResult(ChessboardTilesView.From(this.GetModel<ChessboardModel>()!));
}
