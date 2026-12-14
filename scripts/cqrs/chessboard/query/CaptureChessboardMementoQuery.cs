using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Query;

namespace Bladesmith2048.scripts.cqrs.chessboard.query;

/// <summary>
///     捕获棋盘写前轻量快照，供执行门在部分写入失败时原子回滚。
/// </summary>
public sealed class CaptureChessboardMementoQuery : AbstractAsyncQuery<ChessboardMemento>
{
    protected override Task<ChessboardMemento> OnDoAsync() =>
        Task.FromResult(this.GetModel<ChessboardModel>()!.CaptureMemento());
}
