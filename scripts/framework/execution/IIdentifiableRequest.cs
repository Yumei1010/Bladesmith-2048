namespace Bladesmith2048.scripts.framework.execution;

/// <summary>
///     需要由调用侧指定并回传 <see cref="RequestId" /> 的顶层请求命令接口。
/// </summary>
public interface IIdentifiableRequest
{
    /// <summary>顶层请求唯一标识；贯穿日志追踪与事件回执。</summary>
    string RequestId { get; }
}
