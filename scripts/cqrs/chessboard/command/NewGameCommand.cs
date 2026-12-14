using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     开新局业务入口命令：纯路由转发至 <see cref="ChessboardStartSystem" />。
/// </summary>
public sealed class NewGameCommand(string? requestId = null)
    : AbstractAsyncCommand, IIdentifiableRequest
{
    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    protected override Task OnExecuteAsync() =>
        this.GetSystem<ChessboardStartSystem>()!.StartAsync(RequestId);
}
