using GFramework.Core.Query;
using Bladesmith2048.scripts.cqrs.chessboard.query.result;
using Bladesmith2048.scripts.model.chessboard;

namespace Bladesmith2048.scripts.cqrs.chessboard.query;

/// <summary>
///     读取当前棋盘只读视图：供调试控制台与诊断查询使用；页面首帧展示应走 <c>RequestChessboardSnapshotCommand</c>。
/// </summary>
/// <remarks>
///     必须是异步查询：Godot 侧禁止同步 CQRS 入口（<c>GodotArchitectureContext</c> 会抛
///     <c>GuardSyncCqrs</c>），同步处理器可能落在池线程上碰节点。
/// </remarks>
public sealed class GetChessboardQuery : AbstractAsyncQuery<ChessboardView>
{
    protected override Task<ChessboardView> OnDoAsync()
    {
        var model = this.GetModel<ChessboardModel>()!;
        return Task.FromResult(ChessboardView.From(model));
    }
}
