using Bladesmith2048.scripts.enums.move_direction;
using GFramework.Core.Model;

namespace Bladesmith2048.scripts.model.chessboard;

/// <summary>
///     棋盘模型：一局棋数据的唯一真相源（格子、尺寸、规则、剩余次数）。
/// </summary>
/// <remarks>
///     写入只对系统开放：<see cref="Configure" /> / <see cref="ResetCells" /> / <see cref="SetCell" /> /
///     <see cref="ResetBudget" /> / <see cref="ConsumeMove" />；模型自己不调用系统。
///     视图组件不直接读模型：读数走 <c>GetChessboardQuery</c>，变化靠 <c>ChessboardChangedEvent</c>。
/// </remarks>
public sealed class ChessboardModel : AbstractModel
{
    private ChessboardTile[] _cells;

    /// <summary>建一个按经典规则配置好的空棋盘。</summary>
    public ChessboardModel()
    {
        Profile = ChessboardProfile.Classic4Endless;
        _cells = new ChessboardTile[Profile.CellCount];
        Remaining = Profile.InitialMoves;
    }

    /// <summary>当前规则预设。</summary>
    public ChessboardProfile Profile { get; private set; }

    /// <summary>行数。</summary>
    public int Rows => Profile.Rows;

    /// <summary>列数。</summary>
    public int Cols => Profile.Cols;

    /// <summary>格子总数。</summary>
    public int CellCount => Profile.CellCount;

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public int Remaining { get; private set; }

    /// <summary>只读的格子视图，顺序与索引一致（<c>index = row * Cols + col</c>）。</summary>
    public ReadOnlySpan<ChessboardTile> Cells => _cells;

    /// <summary>按索引取格子，空格为 <see cref="ChessboardTile.Empty" />。</summary>
    public ChessboardTile this[int index] => _cells[index];

    /// <summary>是否还能移动。</summary>
    public bool CanMove => Profile.IsUnlimited || Remaining > 0;

    /// <summary>该方向在当前预设下是否被允许。</summary>
    public bool Allows(MoveDirection direction) => Profile.Allows(direction);

    /// <summary>行列下标 → 格子下标。</summary>
    public int Index(int row, int col) => Profile.Index(row, col);

    /// <inheritdoc />
    protected override void OnInit()
    {
        // 数据由系统写入（开局走 ChessboardStartSystem），模型自身不做初始化
    }

    /// <summary>
    ///     换规则预设：完整有效性校验通过后，剩余次数回到预设初始值；尺寸变化时重建格子缓冲（棋盘清空）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">尺寸超出 <see cref="ChessboardProfile.MinEdge" />..<see cref="ChessboardProfile.MaxEdge" /> 时抛出。</exception>
    public void Configure(ChessboardProfile profile)
    {
        profile.Validate();

        var resized = profile.Rows != Rows || profile.Cols != Cols;
        Profile = profile;
        Remaining = profile.InitialMoves;

        if (resized)
            _cells = new ChessboardTile[profile.CellCount];
    }

    /// <summary>清空棋盘（保留尺寸）。</summary>
    public void ResetCells() => Array.Clear(_cells);

    /// <summary>整盘写入格子；长度必须等于当前格子数，供写命令使用。</summary>
    /// <exception cref="ArgumentException">长度不符时抛出。</exception>
    public void SetCells(ReadOnlySpan<ChessboardTile> cells)
    {
        if (cells.Length != CellCount)
            throw new ArgumentException($"Expected {CellCount} cells but got {cells.Length}", nameof(cells));

        for (var index = 0; index < cells.Length; index++)
            SetCell(index, cells[index]);
    }

    /// <summary>写入一个格子；越界由调用方保证，供生成/合并系统使用。</summary>
    /// <remarks>成分与块绑定且不可分割（<see cref="ChessboardTile" />），空格必然不带成分。</remarks>
    public void SetCell(int index, ChessboardTile tile) => _cells[index] = tile;

    /// <summary>剩余次数回到当前预设的初始值。</summary>
    public void ResetBudget() => Remaining = Profile.InitialMoves;

    /// <summary>消耗一次移动；不限次数或已经为 0 时不变。</summary>
    public void ConsumeMove()
    {
        if (Remaining > 0)
            Remaining--;
    }
}
