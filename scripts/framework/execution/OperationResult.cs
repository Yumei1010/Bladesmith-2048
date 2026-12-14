namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     顶层业务操作的统一结构化结果。
/// </summary>
public sealed record OperationResult(
    OperationOutcome Outcome,
    string? Reason = null,
    string? RequestId = null)
{
    public bool IsApplied => Outcome == OperationOutcome.Applied;

    public static OperationResult Applied(string? requestId = null) =>
        new(OperationOutcome.Applied, null, requestId);

    public static OperationResult NoChange(string? reason = null, string? requestId = null) =>
        new(OperationOutcome.NoChange, reason, requestId);

    public static OperationResult Rejected(string reason, string? requestId = null) =>
        new(OperationOutcome.Rejected, reason, requestId);

    public static OperationResult Canceled(string? requestId = null) =>
        new(OperationOutcome.Canceled, "Canceled", requestId);

    public static OperationResult Failed(string reason, string? requestId = null) =>
        new(OperationOutcome.Failed, reason, requestId);
}
