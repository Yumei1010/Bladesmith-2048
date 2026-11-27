using Bladesmith2048.scripts.component.input_rebind;
using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.framework.input;

/// <summary>捕获适配器的处理结果：是否消费事件、本次提交尝试的描述符与服务结果。</summary>
/// <param name="Consumed">该事件是否被捕获流程消费（不再向下传播）。</param>
/// <param name="Binding">被用于提交尝试的绑定描述符；未提交时为 null。</param>
/// <param name="Result">服务的提交结果；未提交时为 null。</param>
public readonly record struct GodotInputCaptureResult(
    bool Consumed,
    InputBindingDescriptor? Binding,
    RebindResult? Result)
{
    /// <summary>事件未被消费（保持正常传播，捕获会话不受影响）。</summary>
    public static GodotInputCaptureResult Propagate() => new(false, null, null);

    /// <summary>事件被用于一次提交尝试（即使结果为冲突拒绝或提交失败）。</summary>
    public static GodotInputCaptureResult CommitAttempt(InputBindingDescriptor binding, RebindResult result) =>
        new(true, binding, result);
}
