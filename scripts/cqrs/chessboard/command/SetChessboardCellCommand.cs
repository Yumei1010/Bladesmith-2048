using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.model.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     原子写入单个棋盘格子，附带位置与等级摘要供确定性复现追踪。
/// </summary>
public sealed class SetChessboardCellCommand : AbstractAsyncCommand, ITraceSummaryProvider
{
    public required int CellIndex { get; init; }

    public required ChessboardTile Tile { get; init; }

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["cellIndex"] = CellIndex,
            ["tier"] = Tile.Tier
        };

    protected override Task OnExecuteAsync()
    {
        this.GetModel<ChessboardModel>()!.SetCell(CellIndex, Tile);
        return Task.CompletedTask;
    }
}
