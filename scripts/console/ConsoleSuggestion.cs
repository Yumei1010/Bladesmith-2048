// 补全结果与类型枚举放在同一文件，体量很小，拆开只会增加导航成本。
#pragma warning disable MA0048

namespace Bladesmith2048.scripts.console;

/// <summary>补全项类型。</summary>
public enum ConsoleSuggestionKind
{
    /// <summary>命令路径补全。</summary>
    Command,

    /// <summary>命令参数补全。</summary>
    Argument
}

/// <summary>一条控制台补全候选。</summary>
/// <param name="DisplayText">显示文本。</param>
/// <param name="InsertText">接受候选后写入输入框的文本。</param>
/// <param name="Description">说明文本。</param>
/// <param name="ReplaceStart">替换起点。</param>
/// <param name="ReplaceLength">替换长度。</param>
/// <param name="Kind">候选类型。</param>
public sealed record ConsoleSuggestion(
    string DisplayText,
    string InsertText,
    string Description,
    int ReplaceStart,
    int ReplaceLength,
    ConsoleSuggestionKind Kind);

#pragma warning restore MA0048
