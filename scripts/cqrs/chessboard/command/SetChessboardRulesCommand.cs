using Bladesmith2048.scripts.cqrs.chessboard.command.input;
using Bladesmith2048.scripts.framework.execution;
using Bladesmith2048.scripts.system.chessboard;
using GFramework.Core.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command;

/// <summary>
///     切换棋盘规则入口命令：纯路由转发至 <see cref="ChessboardStartSystem" />，
///     开发环境准入校验由业务系统统一判定并产出结果事件。
/// </summary>
public sealed class SetChessboardRulesCommand(SetChessboardRulesCommandInput input, string? requestId = null)
    : AbstractAsyncCommand<SetChessboardRulesCommandInput>(input), IIdentifiableRequest, ITraceSummaryProvider
{
    private readonly SetChessboardRulesCommandInput _input = input;

    public string RequestId { get; } = string.IsNullOrWhiteSpace(requestId)
        ? ExecutionTraceScope.NewRequestId()
        : requestId;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["profileId"] = _input.ProfileId };

    protected override async Task OnExecuteAsync(SetChessboardRulesCommandInput input) =>
        await this.GetSystem<ChessboardStartSystem>()!
            .ApplyProfileAsync(input.ProfileId, RequestId)
            .ConfigureAwait(false);
}
