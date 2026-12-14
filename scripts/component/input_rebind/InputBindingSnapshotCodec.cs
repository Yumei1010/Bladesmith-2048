using System.Text.Json;
using GFramework.Game.Abstractions.Input;

namespace Bladesmith2048.scripts.component.input_rebind;

/// <summary>
///     输入绑定快照的纯 JSON 编解码：一次校验整个文档，坏条目不允许过滤后部分应用。
/// </summary>
/// <remarks>
///     <para>写入 <c>Version=1</c>；读取允许无版本旧格式（<c>Version=0</c>，旧全局导出），
///     不支持的版本明确拒绝；旧格式完整校验后只投影受管理动作，其余合法动作忽略。</para>
///     <para>校验内容：null 动作集合/列表/绑定、空动作名、重复动作名（含 JSON 重复键）、
///     未知枚举、设备/种类/Code 不一致、无穷或 NaN、轴方向冲突——任何一条都返回整体失败。
///     解析错误不能覆盖旧文件。</para>
/// </remarks>
public static class InputBindingSnapshotCodec
{
    private static readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    /// <summary>解析结果。</summary>
    /// <param name="Snapshot">校验通过的快照（Version=0 已投影到受管理动作）。</param>
    /// <param name="Version">文档版本（0=无版本旧格式，1=当前）。</param>
    /// <param name="Error">失败原因（英文）；成功时为 null。</param>
    public sealed record ParseResult(InputBindingSnapshot? Snapshot, int Version, string? Error)
    {
        public bool Succeeded => Snapshot is not null;
    }

    /// <summary>把快照序列化为 JSON 文本（Version=1）。</summary>
    /// <returns>JSON 文本。</returns>
    public static string Serialize(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var dto = new SnapshotDto
        {
            Version = 1,
            Actions = snapshot.Actions.ToDictionary(
                static action => action.ActionName,
                static action => action.Bindings.Select(ToDto).ToList(),
                StringComparer.Ordinal),
        };

        return JsonSerializer.Serialize(dto, _options);
    }

    /// <summary>
    ///     解析 JSON 文本：整体校验，失败给出明确原因。
    /// </summary>
    /// <param name="json">JSON 文本。</param>
    /// <param name="managedActions">受管理动作集合；null 表示不按名单过滤（全部动作必须有效）。</param>
    /// <returns>解析结果（快照或失败原因）。</returns>
    public static ParseResult Deserialize(string? json, IReadOnlySet<string>? managedActions = null) =>
        DeserializeCore(json, managedActions);

    /// <summary>文档解析主体（方法较长：结构校验逐段内联，保证一次失败即整篇拒绝）。</summary>
#pragma warning disable MA0051
    private static ParseResult DeserializeCore(string? json, IReadOnlySet<string>? managedActions)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new ParseResult(null, 0, "The snapshot document is empty");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
            });
        }
        catch (JsonException error)
        {
            return new ParseResult(null, 0, $"The snapshot document is not valid JSON: {error.Message}");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return new ParseResult(null, 0, "The snapshot document root must be an object");

            // 版本：缺失 = 旧全局导出（0）；仅支持 0/1
            var version = 0;
            if (root.TryGetProperty("Version", out var versionElement))
            {
                if (versionElement.ValueKind != JsonValueKind.Number || !versionElement.TryGetInt32(out version))
                    return new ParseResult(null, 0, "The snapshot Version must be an integer");

                if (version is not (0 or 1))
                    return new ParseResult(null, version, $"Snapshot version {version} is not supported");
            }

            // JSON 重复键检测：规范化为 Dictionary 之前拦截
            if (!root.TryGetProperty("Actions", out var actionsElement) || actionsElement.ValueKind != JsonValueKind.Object)
                return new ParseResult(null, version, "The snapshot document is missing the Actions object");

            var actionNames = new List<string>();
            foreach (var property in actionsElement.EnumerateObject())
                actionNames.Add(property.Name);

            if (actionNames.Any(string.IsNullOrWhiteSpace))
                return new ParseResult(null, version, "The snapshot contains an empty action name");

            if (actionNames.Count != actionNames.Distinct(StringComparer.Ordinal).Count())
                return new ParseResult(null, version, "The snapshot contains duplicate action names");

            var managed = managedActions is not null
                ? new HashSet<string>(managedActions, StringComparer.Ordinal)
                : null;

            var actions = new List<InputActionBinding>();
            foreach (var property in actionsElement.EnumerateObject())
            {
                // Version=1 只允许受管理动作；Version=0 是旧全局导出，投影受管理动作、忽略其它合法动作
                if (version == 1 && managed is not null && !managed.Contains(property.Name))
                    return new ParseResult(null, version, $"Action '{property.Name}' is not managed and cannot appear in a managed snapshot (version 1)");

                if (managed is not null && !managed.Contains(property.Name))
                    continue;   // Version=0：忽略旧全局导出里的非受管理动作

                if (property.Value.ValueKind != JsonValueKind.Array)
                    return new ParseResult(null, version, $"The bindings of action '{property.Name}' must be an array");

                var bindings = new List<InputBindingDescriptor>();
                foreach (var bindingElement in property.Value.EnumerateArray())
                {
                    if (bindingElement.ValueKind != JsonValueKind.Object)
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' must be an object");

                    // 结构字段校验（null/缺失都算坏条目 → 整体失败，不过滤）
                    if (!bindingElement.TryGetProperty("Device", out var deviceElement) ||
                        !bindingElement.TryGetProperty("Kind", out var kindElement) ||
                        !bindingElement.TryGetProperty("Code", out var codeElement))
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' is missing required fields");

                    if (deviceElement.ValueKind != JsonValueKind.String || kindElement.ValueKind != JsonValueKind.String)
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' has non-string enum fields");

                    var deviceText = deviceElement.GetString();
                    var kindText = kindElement.GetString();

                    // 数字字符串枚举（如 "999"）不允许：必须命中已定义枚举名
                    if (deviceText is null || !Enum.TryParse<InputDeviceKind>(deviceText, out var device) || !Enum.IsDefined(device))
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' has an unknown device kind '{deviceText}'");

                    if (kindText is null || !Enum.TryParse<InputBindingKind>(kindText, out var kind) || !Enum.IsDefined(kind) || kind == InputBindingKind.Unknown)
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' has an unknown binding kind '{kindText}'");

                    var code = codeElement.GetString();
                    if (string.IsNullOrWhiteSpace(code))
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' has an empty code");

                    var displayName = bindingElement.TryGetProperty("Name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String
                        ? nameElement.GetString()
                        : null;

                    float? axisDirection = null;
                    if (bindingElement.TryGetProperty("AxisDirection", out var axisElement) && axisElement.ValueKind is not JsonValueKind.Null)
                    {
                        if (axisElement.ValueKind != JsonValueKind.Number || !axisElement.TryGetSingle(out var axisValue))
                            return new ParseResult(null, version, $"A binding of action '{property.Name}' has a non-numeric axis direction");

                        if (!float.IsFinite(axisValue) || axisValue is not (1f or -1f))
                            return new ParseResult(null, version, $"A binding of action '{property.Name}' has an axis direction other than -1 or 1");

                        axisDirection = axisValue;
                    }

                    var binding = InputBindingDescriptorFactory.Normalize(
                        new InputBindingDescriptor(device, kind, code, displayName ?? string.Empty, axisDirection));

                    if (binding is null)
                        return new ParseResult(null, version, $"A binding of action '{property.Name}' is inconsistent (device/kind/code/axis direction mismatch)");

                    bindings.Add(binding);
                }

                actions.Add(new InputActionBinding(property.Name, bindings));
            }

            return new ParseResult(new InputBindingSnapshot(actions), version, null);
        }
    }

    /// <summary>框架绑定描述 → 存档 DTO。</summary>
    private static BindingDto ToDto(InputBindingDescriptor binding)
    {
        return new BindingDto
        {
            Device = binding.DeviceKind.ToString(),
            Kind = binding.BindingKind.ToString(),
            Code = binding.Code,
            Name = binding.DisplayName,
            AxisDirection = binding.AxisDirection,
        };
    }

    /// <summary>存档根对象。</summary>
    private sealed class SnapshotDto
    {
        /// <summary>快照版本（1 = 当前；读取允许缺失的旧格式）。</summary>
        public int Version { get; set; }

        /// <summary>动作名 → 绑定列表。</summary>
        public Dictionary<string, List<BindingDto>>? Actions { get; set; }
    }

    /// <summary>单条绑定的存档结构。</summary>
    private sealed class BindingDto
    {
        /// <summary>设备类别（枚举名字符串）。</summary>
        public string Device { get; set; } = string.Empty;

        /// <summary>绑定种类（枚举名字符串）。</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>绑定 Code。</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>显示名。</summary>
        public string? Name { get; set; }

        /// <summary>轴方向（仅轴绑定有值）。</summary>
        public float? AxisDirection { get; set; }
    }
}
