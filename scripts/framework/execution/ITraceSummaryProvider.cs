namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     可选摘要接口：供具体 Command / Query 向公共追踪执行器提供轻量业务字段。
/// </summary>
/// <remarks>
///     实现只能读取当前已持有数据，严禁为采集摘要额外发送 Query 或消费随机数。
/// </remarks>
public interface ITraceSummaryProvider
{
    IReadOnlyDictionary<string, object?>? GetInputSummary() => null;

    IReadOnlyDictionary<string, object?>? GetResultSummary(object? result) => null;
}
