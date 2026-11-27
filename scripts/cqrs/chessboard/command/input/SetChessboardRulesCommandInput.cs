using GFramework.Cqrs.Abstractions.Cqrs.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command.input;

/// <summary>切换棋盘规则配置的命令入参。</summary>
public sealed class SetChessboardRulesCommandInput : ICommandInput
{
    /// <summary>规则配置 id，例如 <c>classic4_endless</c>。</summary>
    public string ProfileId { get; set; } = string.Empty;
}
