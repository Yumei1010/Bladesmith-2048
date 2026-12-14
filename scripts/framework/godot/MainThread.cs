using Godot;

namespace Bladesmith2048.scripts.framework.godot;

/// <summary>
///     把异步步骤贴回 Godot 主线程执行。
/// </summary>
/// <remarks>
///     节点只能在主线程访问；<c>await</c> 之后的续体落点由同步上下文与实现细节决定，
///     不能假定它自然回到主线程，也不能假定 TaskCompletionSource 的续体默认异步。
///     纯逻辑组件（如 <see cref="component.action_queue.ActionQueue" />）不该依赖 Godot，
///     因此由这一侧提供调度器，把每个步骤显式送回主线程，并在结果设置时再次投递，
///     保证等待方的续体在主线程继续。
/// </remarks>
public static class MainThread
{
    /// <summary>
    ///     在主线程执行一步异步逻辑，完成（或失败）后再回到主线程完成返回的任务。
    /// </summary>
    /// <remarks>
    ///     结果必须也在主线程设置：<c>await</c> 方会在设置结果的线程上续跑，
    ///     否则调用方以为回到了主线程，实际上仍在池线程。代价是每次多等一帧。
    /// </remarks>
    public static Task RunAsync(Func<Task> step)
    {
        var completion = new TaskCompletionSource();

        // 必须用语句体的 Action：表达式体 lambda 会被推断成 Func<Task>，
        // Godot 在 CallDeferred 时会把返回值当 Variant 转换而报错
        Callable.From(() =>
        {
            _ = RunStepAsync(step, completion);
        }).CallDeferred();

        return completion.Task;
    }

    /// <summary>
    ///     将事件或异步回调延迟投递到 Godot 主线程，并在执行前统一执行节点有效性与会话守卫。
    /// </summary>
    public static void PostIfValid(Node node, Func<bool> sessionGuard, Action action)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(sessionGuard);
        ArgumentNullException.ThrowIfNull(action);

        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree() || !sessionGuard())
            {
                return;
            }

            action();
        }).CallDeferred();
    }

    private static async Task RunStepAsync(Func<Task> step, TaskCompletionSource completion)
    {
        try
        {
            await step();
            Callable.From(() => completion.TrySetResult()).CallDeferred();
        }
        catch (Exception exception)
        {
            Callable.From(() => completion.TrySetException(exception)).CallDeferred();
        }
    }
}
