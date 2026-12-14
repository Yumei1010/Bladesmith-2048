using Bladesmith2048.scripts.enums.element;

namespace Bladesmith2048.scripts.domain.chessboard;

/// <summary>
///     棋盘上的一块：等级（显示分与合并判定）加上隐藏的金属元素含量。
/// </summary>
/// <remarks>
///     <para>空格用 <see cref="Empty" />（<see cref="Tier" /> 为 0）表示，且不允许携带成分；
///     可生成的等级档只有 <see cref="SmallTier" /> 与 <see cref="MediumTier" />（更高档只由合并产出），
///     配置 schema 的 tier 枚举与这里保持一致。</para>
///     <para>成分是块的属性，外部只通过块级 API 读写（索引器、<see cref="With" />）；
///     合并时等级翻倍、成分逐项相加，所以两块同等级的矿合成后仍保留双方的成分。</para>
///     <para>不可变值类型：所有修改方法都返回新实例，内部缓冲不对外暴露。
///     零成分在存储上归一为无缓冲，保证默认空值与显式构造的无成分块相等且哈希一致。</para>
/// </remarks>
public readonly struct ChessboardTile : IEquatable<ChessboardTile>
{
    private static readonly int _elementCount = Enum.GetValues<Elements>().Length;

    private readonly int _tier;
    private readonly int[]? _amounts;

    private ChessboardTile(int tier, int[]? amounts)
    {
        _tier = tier;
        _amounts = amounts;
    }

    /// <summary>按等级建一块，不含任何元素成分（矿石未接入时用）。</summary>
    /// <param name="tier">等级；不允许为负。</param>
    /// <exception cref="ArgumentOutOfRangeException">等级为负时抛出。</exception>
    public ChessboardTile(int tier)
    {
        if (tier < 0)
            throw new ArgumentOutOfRangeException(nameof(tier), tier, "Tier cannot be negative");

        _tier = tier;
        _amounts = null;
    }

    /// <summary>
    ///     批量装配工厂：按元素枚举顺序复制一份含量表。
    /// </summary>
    /// <remarks>
    ///     供配方装配使用；复制传入缓冲区，后续修改输入不影响方块。
    ///     等级、含量与空格不变量在所有构造与修改路径上共同生效；等级 0 只接受全零含量；
    ///     全零统一使用无缓冲表示，是否为空格由等级决定。
    /// </remarks>
    /// <param name="tier">等级；不允许为负。</param>
    /// <param name="amounts">含量表，长度须与元素枚举一致；不允许负值。</param>
    /// <exception cref="ArgumentOutOfRangeException">等级为负或含量为负时抛出。</exception>
    /// <exception cref="ArgumentException">空格（等级 0）携带正含量时抛出。</exception>
    internal static ChessboardTile FromAmounts(int tier, ReadOnlySpan<int> amounts)
    {
        if (tier < 0)
            throw new ArgumentOutOfRangeException(nameof(tier), tier, "Tier cannot be negative");

        if (amounts.Length != _elementCount)
            throw new ArgumentException($"Amount buffer length {amounts.Length} does not match {_elementCount} elements", nameof(amounts));

        foreach (var amount in amounts)
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amounts), amount, "Element amount cannot be negative");

        var hasAmounts = amounts.IndexOfAnyExcept(0) >= 0;
        if (tier == 0 && hasAmounts)
            throw new ArgumentException("A tier 0 tile cannot carry element composition; composition belongs to a non-empty tile", nameof(amounts));

        return hasAmounts ? new ChessboardTile(tier, amounts.ToArray()) : new ChessboardTile(tier, null);
    }

    /// <summary>空格。</summary>
    public static ChessboardTile Empty => default;

    /// <summary>小块等级（生成档下限）。</summary>
    public const int SmallTier = 2;

    /// <summary>中块等级（生成档上限；更高档只由合并产出）。</summary>
    public const int MediumTier = 4;

    /// <summary>等级：显示在格子上，也是合并判定依据。</summary>
    public int Tier => _tier;

    /// <summary>是否为空格。</summary>
    public bool IsEmpty => _tier <= 0;

    /// <summary>取某个元素的含量；未记录时为 0。</summary>
    public int this[Elements element] => _amounts?[(int)element] ?? 0;

    /// <summary>元素含量合计。</summary>
    public int Total
    {
        get
        {
            if (_amounts is null)
                return 0;

            var total = 0;
            foreach (var amount in _amounts)
                total += amount;

            return total;
        }
    }

    /// <summary>是否不含任何元素成分。</summary>
    public bool HasNoElements => _amounts is null;

    /// <summary>
    ///     纯度：铁占总量的比例（<c>Fe / Total</c>）。
    /// </summary>
    /// <remarks>
    ///     派生值，不存储；总量为 0（不含任何元素）时约定为 0。
    ///     配方只决定生成时的初始含量，合并是纯累加，纯度随合并自然变化。
    /// </remarks>
    public double Purity => Total == 0 ? 0d : (double)this[Elements.Fe] / Total;

    /// <summary>返回替换某个元素含量后的新块。</summary>
    /// <param name="element">目标元素。</param>
    /// <param name="amount">新含量；不允许为负。</param>
    /// <returns>写入 0 后不含任何成分时返回不带缓冲的等值方块（空格返回空格本身）。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount" /> 为负数时抛出。</exception>
    /// <exception cref="InvalidOperationException">空格写入正含量时抛出（成分属于块，空格不带成分）。</exception>
    public ChessboardTile With(Elements element, int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Element amount cannot be negative");

        if (_tier <= 0 && amount > 0)
            throw new InvalidOperationException("An empty tile cannot carry element composition; composition belongs to a tile");

        var copy = _amounts is null ? new int[_elementCount] : (int[])_amounts.Clone();
        copy[(int)element] = amount;
        return copy.IndexOfAnyExcept(0) < 0 ? new ChessboardTile(_tier, null) : new ChessboardTile(_tier, copy);
    }

    /// <summary>
    ///     与同等级的另一块合并：等级翻倍，元素含量逐项相加。
    /// </summary>
    /// <param name="other">另一块，必须与当前块同等级且非空。</param>
    /// <exception cref="ArgumentException">两块等级不同或任一方为空格时抛出（合并只发生在非空同等级之间）。</exception>
    public ChessboardTile Merge(ChessboardTile other)
    {
        if (_tier <= 0 || other._tier <= 0)
            throw new ArgumentException($"Empty tile cannot be merged: {_tier} + {other._tier}", nameof(other));

        if (other.Tier != Tier)
            throw new ArgumentException($"Tier mismatch: {Tier} cannot merge with {other.Tier}", nameof(other));

        var sum = new int[_elementCount];
        for (var index = 0; index < _elementCount; index++)
            sum[index] = (_amounts?[index] ?? 0) + (other._amounts?[index] ?? 0);

        return sum.IndexOfAnyExcept(0) < 0 ? new ChessboardTile(_tier * 2, null) : new ChessboardTile(_tier * 2, sum);
    }

    /// <summary>相等比较：等级与全部元素含量一致才算相等（零成分与无缓冲等价）。</summary>
    public bool Equals(ChessboardTile other) => _tier == other._tier && SameAmounts(_amounts, other._amounts);

    private static bool SameAmounts(int[]? left, int[]? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        return left.AsSpan().SequenceEqual(right);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ChessboardTile other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(_tier);
        if (_amounts is not null)
            foreach (var amount in _amounts)
                hash.Add(amount);

        return hash.ToHashCode();
    }

    /// <summary>相等比较。</summary>
    public static bool operator ==(ChessboardTile left, ChessboardTile right) => left.Equals(right);

    /// <summary>不等比较。</summary>
    public static bool operator !=(ChessboardTile left, ChessboardTile right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString()
    {
        if (_tier == 0)
            return "empty";

        if (_amounts is null)
            return $"{_tier}";

        var parts = new List<string> { $"tier:{_tier}" };
        foreach (var element in Enum.GetValues<Elements>())
        {
            var amount = _amounts[(int)element];
            if (amount != 0)
                parts.Add($"{element}:{amount}");
        }

        return string.Join(", ", parts);
    }
}
