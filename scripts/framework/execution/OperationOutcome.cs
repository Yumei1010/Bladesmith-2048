namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     顶层业务入口与请求回执共享的五终态结果。
/// </summary>
public enum OperationOutcome
{
    Applied,
    NoChange,
    Rejected,
    Canceled,
    Failed
}
