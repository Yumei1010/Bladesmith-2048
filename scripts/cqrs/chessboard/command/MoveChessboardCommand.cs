using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     棋盘移动业务入口命令：纯路由转发至 <see cref="ChessboardMoveSystem" />。
/// </summary>
public sealed class MoveChessboardCommand(MoveChessboardCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<MoveChessboardCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly MoveChessboardCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["direction"] = _input.Direction.ToString() };

    protected override async Task OnExecuteAsync(MoveChessboardCommandInput input) =>
        await this.GetSystem<ChessboardMoveSystem>()!
            .TryMoveAsync(input.Direction, RequestId)
            .ConfigureAwait(false);
}
