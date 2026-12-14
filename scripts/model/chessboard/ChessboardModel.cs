using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.move_direction;
using GFramework.Core.Model;

namespace Bladesmith2048.scripts.model.chessboard;

/// <summary>
///     棋盘模型：单局棋盘数据的唯一权威真相源（格子、规则、剩余次数与状态版本）。
/// </summary>
/// <remarks>
///     只守护数据结构不变量与纯派生属性，不反向依赖 CQRS/System/Godot；
///     切换规则是否重置次数属于业务策略，由编排系统显式组合写入命令决定。
/// </remarks>
public sealed class ChessboardModel : AbstractModel
{
    private ChessboardTile[] _cells;

    public ChessboardModel()
    {
        Profile = ChessboardProfile.Classic4Endless;
        _cells = new ChessboardTile[Profile.CellCount];
        Remaining = Profile.InitialMoves;
    }

    public ChessboardProfile Profile { get; private set; }

    public int Rows => Profile.Rows;

    public int Cols => Profile.Cols;

    public int CellCount => Profile.CellCount;

    /// <summary>剩余移动次数；负数表示不限次数。</summary>
    public int Remaining { get; private set; }

    /// <summary>单调递增状态版本：按每次有效顶层业务变更提交递增 1。</summary>
    public long StateVersion { get; private set; }

    /// <summary>只读格子视图，行优先（<c>index = row * Cols + col</c>）。</summary>
    public ReadOnlySpan<ChessboardTile> Cells => _cells;

    public ChessboardTile this[int index] => _cells[index];

    public bool CanMove => Profile.IsUnlimited || Remaining > 0;

    public bool Allows(MoveDirection direction) => Profile.Allows(direction);

    public int Index(int row, int col) => Profile.Index(row, col);

    protected override void OnInit()
    {
    }

    /// <summary>
    ///     切换规则预设并守护尺寸与格子数组长度不变量；不隐式重置剩余次数。
    /// </summary>
    public void Configure(ChessboardProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        profile.Validate();

        var resized = profile.Rows != Rows || profile.Cols != Cols;
        Profile = profile;

        if (resized)
        {
            _cells = new ChessboardTile[profile.CellCount];
        }
    }

    public void ResetCells() => Array.Clear(_cells);

    public void SetCells(ReadOnlySpan<ChessboardTile> cells)
    {
        if (cells.Length != CellCount)
        {
            throw new ArgumentException($"Expected {CellCount} cells but got {cells.Length}.", nameof(cells));
        }

        for (var index = 0; index < cells.Length; index++)
        {
            SetCell(index, cells[index]);
        }
    }

    public void SetCell(int index, ChessboardTile tile)
    {
        if ((uint)index >= (uint)_cells.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Cell index is out of board bounds.");
        }

        _cells[index] = tile;
    }

    public void SetRemaining(int remaining) => Remaining = remaining;

    public void ResetBudget() => Remaining = Profile.InitialMoves;

    public void ConsumeMove()
    {
        if (Remaining > 0)
        {
            Remaining--;
        }
    }

    /// <summary>由顶层有效业务变更提交边界递增 1；拒绝、无变化与回滚不得调用。</summary>
    public void AdvanceVersion() => StateVersion++;

    /// <summary>捕获写前轻量快照，供执行门在部分写入失败时原子回滚。</summary>
    public ChessboardMemento CaptureMemento() =>
        new(Profile, _cells.ToArray(), Remaining, StateVersion);

    /// <summary>从写前快照原子还原全部权威状态（含版本号）。</summary>
    public void RestoreMemento(ChessboardMemento memento)
    {
        ArgumentNullException.ThrowIfNull(memento);

        Profile = memento.Profile;
        _cells = memento.Cells.ToArray();
        Remaining = memento.Remaining;
        StateVersion = memento.StateVersion;
    }
}
