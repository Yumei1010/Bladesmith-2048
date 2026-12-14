using System.Threading;

namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     泛化业务执行门：保证同一聚合/会话边界内的顶层请求串行执行，
///     允许内部嵌套原子步骤沿当前租约放行，并拦截门内误重入顶层入口。
/// </summary>
/// <remarks>
///     只持有非业务执行态（信号量与当前租约标记），不保存任何业务状态。
/// </remarks>
public sealed class OperationGate : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly AsyncLocal<object?> _activeLease = new();
    private int _disposed;

    public OperationGate(string scopeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeName);
        ScopeName = scopeName;
    }

    public string ScopeName { get; }

    /// <summary>当前异步执行流是否已持有本执行门租约。</summary>
    public bool IsHeldByCurrentFlow => _activeLease.Value is not null;

    /// <summary>
    ///     串行执行顶层操作；若当前异步流已持有本门租约，立即抛出 <see cref="InvalidOperationException" /> 阻止重入。
    /// </summary>
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        ThrowIfDisposed();

        if (_activeLease.Value is not null)
        {
            throw new InvalidOperationException(
                $"Top-level operation cannot re-enter active OperationGate '{ScopeName}'.");
        }

        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        var lease = new object();
        _activeLease.Value = lease;
        try
        {
            return await action(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _activeLease.Value = null;
            _semaphore.Release();
        }
    }

    /// <summary>无返回值的顶层串行执行重载。</summary>
    public Task ExecuteAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        return ExecuteAsync<bool>(
            async ct =>
            {
                await action(ct).ConfigureAwait(false);
                return true;
            },
            cancellationToken);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _semaphore.Dispose();
        }
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            throw new ObjectDisposedException(nameof(OperationGate));
        }
    }
}
