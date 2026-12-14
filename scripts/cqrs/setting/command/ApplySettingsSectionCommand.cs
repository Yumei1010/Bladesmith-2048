using Bladesmith2048.scripts.cqrs.setting.command.result;
using Bladesmith2048.scripts.framework.execution;
using GFramework.Core.Command;
using GFramework.Game.Abstractions.Setting;

namespace Bladesmith2048.scripts.cqrs.setting.command;

/// <summary>
///     显式可观测的引擎应用命令：经 <see cref="ISettingsModel.AllApplicators" /> 逐个调用匹配分组的应用器，
///     捕获真实应用异常并返回 <see cref="SettingsApplyResult" />，绕开框架 <c>SettingsSystem.Apply</c> 吞异常的盲区。
/// </summary>
public sealed class ApplySettingsSectionCommand(Type? dataType = null)
    : AbstractAsyncCommand<EmptyCommandInput, SettingsApplyResult>(new EmptyCommandInput()), ITraceSummaryProvider
{
    public Type? DataType { get; } = dataType;

    public IReadOnlyDictionary<string, object?> GetInputSummary() =>
        new Dictionary<string, object?>(StringComparer.Ordinal) { ["section"] = DataType?.Name ?? "All" };

    public IReadOnlyDictionary<string, object?> GetResultSummary(object? result)
    {
        if (result is not SettingsApplyResult apply)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["succeeded"] = apply.Succeeded,
            ["appliedCount"] = apply.AppliedCount,
            ["error"] = apply.Error
        };
    }

    protected override async Task<SettingsApplyResult> OnExecuteAsync(EmptyCommandInput input)
    {
        var model = this.GetModel<ISettingsModel>()!;
        var targets = model.AllApplicators()
            .Where(applicator => DataType is null || applicator.DataType == DataType)
            .ToArray();

        var appliedCount = 0;
        var errors = new List<string>();
        foreach (var applicator in targets)
        {
            try
            {
                await applicator.ApplyAsync().ConfigureAwait(false);
                appliedCount++;
            }
            catch (Exception ex)
            {
                errors.Add($"{applicator.GetType().Name}: {ex.Message}");
            }
        }

        return errors.Count == 0
            ? new SettingsApplyResult(true, appliedCount, null)
            : new SettingsApplyResult(false, appliedCount, string.Join("; ", errors));
    }
}
