using Bladesmith2048.scripts.enums.move_direction;
using GFramework.Cqrs.Abstractions.Cqrs.Command;

namespace Bladesmith2048.scripts.cqrs.chessboard.command.input;

/// <summary>棋盘移动命令入参。</summary>
public sealed class MoveChessboardCommandInput : ICommandInput
{
    /// <summary>移动方向。</summary>
    public MoveDirection Direction { get; set; }
}
