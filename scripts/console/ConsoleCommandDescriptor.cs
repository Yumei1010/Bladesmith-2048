namespace Bladesmith2048.scripts.console;

/// <summary>
///     一条控制台命令的静态描述，来源于 resource/config/console/commands 下的 YAML。
/// </summary>
/// <param name="Id">稳定主键。</param>
/// <param name="Name">实际输入路径，可含空格。</param>
/// <param name="Path">按空格拆分后的路径 token。</param>
/// <param name="Aliases">别名路径列表。</param>
/// <param name="Description">命令说明。</param>
/// <param name="Usage">用法提示。</param>
/// <param name="Category">帮助分组。</param>
/// <param name="Handler">C# handler 的稳定 id。</param>
/// <param name="DevOnly">是否只在 Development 环境注册。</param>
/// <param name="Order">排序值，越小越靠前。</param>
/// <param name="Hidden">是否从 help 列表隐藏。</param>
public sealed record ConsoleCommandDescriptor(
    string Id,
    string Name,
    IReadOnlyList<string> Path,
    IReadOnlyList<string> Aliases,
    string Description,
    string Usage,
    string Category,
    string Handler,
    bool DevOnly,
    int Order,
    bool Hidden);
