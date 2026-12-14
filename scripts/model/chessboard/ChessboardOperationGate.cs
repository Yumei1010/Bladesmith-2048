using System.Threading;
using Bladesmith2048.scripts.framework.execution;
using GFramework.Core.Abstractions.Utility;

namespace Bladesmith2048.scripts.model.chessboard;

/// <summary>
///     棋盘聚合执行门：由移动、开局、规则切换与快照交付共用，保证棋盘读写严格串行且绝不重入自锁。
/// </summary>
public sealed class ChessboardOperationGate : IUtility, IDisposable
{
    private readonly OperationGate _gate = new("chessboard");

    public bool IsHeldByCurrentFlow => _gate.IsHeldByCurrentFlow;

    public Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default) =>
        _gate.ExecuteAsync(action, cancellationToken);

    public Task ExecuteAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default) =>
        _gate.ExecuteAsync(action, cancellationToken);

    public void Dispose() => _gate.Dispose();
}
