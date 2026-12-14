using System.Collections.Immutable;
using Bladesmith2048.scripts.enums.move_direction;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     棋盘规则预设：尺寸、允许方向、初始移动次数与生成概率。
/// </summary>
/// <remarks>
///     <para>只是可选清单与默认值；一局棋的当前规则由 <see cref="ChessboardModel.Profile" /> 持有，
///     当前剩余次数由 <see cref="ChessboardModel.Remaining" /> 保存——预设只提供初始值。</para>
///     <para>方向集合在赋值时复制成私有快照，外部（含 <c>with</c> 赋值）修改原列表不影响已建预设，
///     也无法向下转换取回内部可写数组。</para>
/// </remarks>
/// <param name="Id">预设 id，例如 <c>classic4_endless</c>。</param>
/// <param name="Rows">行数。</param>
/// <param name="Cols">列数。</param>
/// <param name="InitialMoves">初始移动次数；负数表示不限次数，0 表示没有可用次数。</param>
/// <param name="TwoChance">生成 2 的概率，其余情况生成 4；取值 0..1（含端点）。</param>
public sealed record ChessboardProfile(
    string Id,
    int Rows,
    int Cols,
    int InitialMoves = -1,
    double TwoChance = 0.9)
{
    /// <summary>允许的最小边长。</summary>
    public const int MinEdge = 2;

    /// <summary>允许的最大边长；防止误配尺寸把线表撑爆。</summary>
    public const int MaxEdge = 16;

    /// <summary>上下左右 4 个正方向。</summary>
    internal static ImmutableArray<MoveDirection> FourWay { get; } =
        [MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right];

    /// <summary>4 正 + 4 斜共 8 个方向。</summary>
    internal static ImmutableArray<MoveDirection> EightWay { get; } = [.. Enum.GetValues<MoveDirection>()];

    /// <summary>4 向、不限次数。</summary>
    public static ChessboardProfile Classic4Endless { get; } =
        new("classic4_endless", 4, 4) { Directions = FourWay };

    /// <summary>4 向、100 步。</summary>
    public static ChessboardProfile Classic4Limited100 { get; } =
        new("classic4_100", 4, 4, 100) { Directions = FourWay };

    /// <summary>8 向、不限次数。</summary>
    public static ChessboardProfile EightWayEndless { get; } =
        new("eight_way_endless", 4, 4) { Directions = EightWay };

    /// <summary>内置预设清单。</summary>
    public static ImmutableArray<ChessboardProfile> All { get; } =
        [Classic4Endless, Classic4Limited100, EightWayEndless];

    /// <summary>格子总数。</summary>
    public int CellCount => Rows * Cols;

    /// <summary>允许的移动方向（赋值时复制的私有快照）。</summary>
    public IReadOnlyList<MoveDirection> Directions
    {
        get => _directions;
        init
        {
            if (value is null)
                throw new ArgumentNullException(nameof(value), "Profile directions cannot be null");

            _directions = new DirectionSet(value);
        }
    }

    private readonly IReadOnlyList<MoveDirection> _directions = new DirectionSet([]);

    /// <summary>是否不限次数。</summary>
    public bool IsUnlimited => InitialMoves < 0;

    /// <summary>该方向在本次预设下是否被允许。</summary>
    public bool Allows(MoveDirection direction) => Directions.Contains(direction);

    /// <summary>是否恰好是 4 正方向玩法。</summary>
    public bool IsFourWay => Directions.Count == FourWay.Length && FourWay.All(Allows);

    /// <summary>是否 8 向全覆盖。</summary>
    public bool IsEightWay => Directions.Count == EightWay.Length && EightWay.All(Allows);

    /// <summary>行列下标 → 格子下标。</summary>
    public int Index(int row, int col) => row * Cols + col;

    /// <summary>按 id 查内置预设。</summary>
    /// <exception cref="ArgumentException">id 不存在时抛出。</exception>
    public static ChessboardProfile Find(string id) =>
        All.FirstOrDefault(profile => string.Equals(profile.Id, id, StringComparison.Ordinal))
        ?? throw new ArgumentException($"Unknown chessboard profile: {id}", nameof(id));

    /// <summary>
    ///     校验棋盘边长是否在 <see cref="MinEdge" />..<see cref="MaxEdge" /> 之间；
    ///     尺寸校验的唯一实现，预设实例与几何系统都从这里走。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">超出支持范围时抛出。</exception>
    public static void ValidateEdges(int rows, int cols)
    {
        if (rows is < MinEdge or > MaxEdge || cols is < MinEdge or > MaxEdge)
            throw new ArgumentOutOfRangeException(
                $"Board size {rows}×{cols} is out of the supported range {MinEdge}..{MaxEdge}");
    }

    /// <summary>
    ///     完整有效性校验：尺寸、id、方向集合与生成概率。
    /// </summary>
    /// <remarks>
    ///     <see cref="ChessboardModel.Configure" /> 在改写模型前必须调用本方法；
    ///     无效预设不允许作为对局配置写入模型。
    /// </remarks>
    /// <exception cref="ArgumentException">id 空白、方向集合为空、含未定义方向或重复方向时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">尺寸越界或 <see cref="TwoChance" /> 不在 0..1（含端点）时抛出。</exception>
    /// <remarks>MA0015：无参方法内 paramName 只用于标记出错字段而非方法参数，属有意保留。</remarks>
#pragma warning disable MA0015
    public void Validate()
    {
        ValidateEdges(Rows, Cols);

        if (string.IsNullOrWhiteSpace(Id))
            throw new ArgumentException("Profile id cannot be blank", nameof(Id));

        if (Directions.Count == 0)
            throw new ArgumentException("Profile directions cannot be empty", nameof(Directions));

        if (Directions.Any(direction => !Enum.IsDefined(direction)))
            throw new ArgumentException("Profile directions contain an undefined move direction", "directions");

        if (Directions.Distinct().Count() != Directions.Count)
            throw new ArgumentException("Profile directions contain duplicates", "directions");

        if (!double.IsFinite(TwoChance) || TwoChance is < 0.0 or > 1.0)
            throw new ArgumentOutOfRangeException("twoChance", TwoChance, "TwoChance must be a finite value in 0..1 (endpoints included)");
    }
#pragma warning restore MA0015

    /// <summary>相等比较：id、尺寸、初始次数、生成概率与方向内容一致才算相等。</summary>
    public bool Equals(ChessboardProfile? other) =>
        other is not null
        && string.Equals(Id, other.Id, StringComparison.Ordinal)
        && Rows == other.Rows
        && Cols == other.Cols
        && InitialMoves == other.InitialMoves
        && TwoChance.Equals(other.TwoChance)
        && _directions.SequenceEqual(other._directions);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Id);
        hash.Add(Rows);
        hash.Add(Cols);
        hash.Add(InitialMoves);
        hash.Add(TwoChance);
        foreach (var direction in _directions)
            hash.Add(direction);

        return hash.ToHashCode();
    }

    /// <summary>方向集合的私有只读快照：内部数组不可从外部获取。</summary>
    private sealed class DirectionSet : IReadOnlyList<MoveDirection>
    {
        private readonly MoveDirection[] _items;

        public DirectionSet(IEnumerable<MoveDirection> source) => _items = [.. source];

        public int Count => _items.Length;

        public MoveDirection this[int index] => _items[index];

        public IEnumerator<MoveDirection> GetEnumerator() => ((IEnumerable<MoveDirection>)_items).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
