using System.Threading;
using Bladesmith2048.scripts.framework.execution;
using GFramework.Core.Abstractions.Utility;

namespace Bladesmith2048.scripts.model.setting;

/// <summary>
///     设置域执行门：串行化音频、画面、语言、重置、保存与快照读取操作，防止并发读写交错。
/// </summary>
public sealed class SettingsOperationGate : IUtility, IDisposable
{
    private readonly OperationGate _gate = new("settings");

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
