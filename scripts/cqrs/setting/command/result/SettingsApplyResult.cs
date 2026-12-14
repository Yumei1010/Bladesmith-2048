namespace Bladesmith2048.scripts.cqrs.setting.command.result;

/// <summary>
///     设置应用器执行结果：显式反馈引擎应用是否全部成功，不再被框架内部吞异常掩盖。
/// </summary>
public sealed record SettingsApplyResult(bool Succeeded, int AppliedCount, string? Error);
