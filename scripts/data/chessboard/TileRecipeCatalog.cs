using Bladesmith2048.scripts.domain.chessboard;
using Bladesmith2048.scripts.enums.element;
using Bladesmith2048.scripts.enums.tile;
using GFramework.Core.Abstractions.Utility;
using GFramework.Game.Abstractions.Config;
using GFramework.Game.Config.Generated;

// 配方与配方目录在一个文件：配方是目录的私有实现，对外只暴露目录级 API（RollTile）。
#pragma warning disable MA0048

namespace Bladesmith2048.scripts.data.chessboard;

/// <summary>
///     块配方目录：从配置加载全部块配方，对外只提供「按权重掷一块」。
/// </summary>
/// <remarks>
///     <para>YAML 是配方的唯一真相源（resource/config/chessboard/tiles），代码不保留硬编码默认值。</para>
///     <para>注册为 Utility 而不是 System：它没有业务生命周期，只是被生成系统取用的只读目录。
///     配方按配置的 <c>tier</c> 分进等级候选池，生成时只从对应等级的池里抽，
///     等级与空位的随机消费仍由生成系统控制。</para>
/// </remarks>
public sealed class TileRecipeCatalog : IUtility
{
    /// <summary>按等级分池的可生成配方；只收 <c>spawnWeight &gt; 0</c> 的行。</summary>
    private readonly Dictionary<int, List<TileRecipe>> _spawnable = [];

    /// <summary>各等级池的总权重（抽取用）。</summary>
    private readonly Dictionary<int, int> _totalWeight = [];

    /// <summary>从配置注册表构建目录。</summary>
    /// <param name="registry">已加载的配置表。</param>
    /// <exception cref="InvalidOperationException">没有任何配方或全部权重为 0 时抛出。</exception>
    public TileRecipeCatalog(IConfigRegistry registry)
        : this(registry.GetChessboardTileTable().All())
    {
    }

    /// <summary>测试装配用：直接以配置行构建目录（不走注册表）。</summary>
    /// <param name="configs">配置行。</param>
    internal TileRecipeCatalog(IEnumerable<ChessboardTileConfig> configs)
    {
        var count = 0;
        foreach (var config in configs)
        {
            count++;
            var recipe = TileRecipe.From(config);

            if (recipe.SpawnWeight <= 0)
                continue;

            if (!recipe.TierIsSpawnable)
                throw new ArgumentException(
                    $"Tile recipe {recipe.Id} has unsupported tier {recipe.Tier} (expected {ChessboardTile.SmallTier} or {ChessboardTile.MediumTier})",
                    nameof(configs));

            if (!_spawnable.TryGetValue(recipe.Tier, out var pool))
            {
                pool = [];
                _spawnable[recipe.Tier] = pool;
                _totalWeight[recipe.Tier] = 0;
            }

            pool.Add(recipe);
            _totalWeight[recipe.Tier] += recipe.SpawnWeight;
        }

        if (count == 0)
            throw new InvalidOperationException("Tile recipe table is empty: no configurations under resource/config/chessboard/tiles");

        if (_spawnable.Count == 0)
            throw new InvalidOperationException("No tile recipe has spawnWeight > 0");
    }

    /// <summary>
    ///     从指定等级的候选池按权重掷一块。
    /// </summary>
    /// <param name="random">随机源。</param>
    /// <param name="tier">块等级（由生成系统按 twoChance 决定），仅接受 <see cref="ChessboardTile.SmallTier" /> 或 <see cref="ChessboardTile.MediumTier" />。</param>
    /// <returns>成分就绪的块。</returns>
    /// <exception cref="ArgumentOutOfRangeException">等级不是可生成的两个档位时抛出。</exception>
    /// <exception cref="InvalidOperationException">该等级没有可生成的配方（全部权重为 0）时抛出；不跨等级兜底。</exception>
    public ChessboardTile RollTile(Random random, int tier)
    {
        if (tier is not (ChessboardTile.SmallTier or ChessboardTile.MediumTier))
            throw new ArgumentOutOfRangeException(nameof(tier), tier, $"Spawn tier must be {ChessboardTile.SmallTier} or {ChessboardTile.MediumTier}");

        if (!_spawnable.TryGetValue(tier, out var pool))
            throw new InvalidOperationException($"No tile recipe has spawnWeight > 0 for tier {tier}");

        var total = _totalWeight[tier];
        var roll = random.Next(total);
        foreach (var recipe in pool)
        {
            roll -= recipe.SpawnWeight;
            if (roll >= 0)
                continue;

            return recipe.RollTile(random, tier);
        }

        return pool[^1].RollTile(random, tier);
    }

    /// <summary>
    ///     一种可生成块的配方：矿种、基础成分、伴生元素与生成权重。
    /// </summary>
    /// <remarks>
    ///     配方只决定生成时的初始成分；合并是纯累加，之后含量变化不再受配方约束。
    ///     枚举名解析失败（配置写错）会抛异常，fail-fast。
    /// </remarks>
    private sealed class TileRecipe
    {
        private static readonly int _elementCount = Enum.GetValues<Elements>().Length;

        private TileRecipe(
            string id,
            Ores? ore,
            int tier,
            int[]? baseAmounts,
            IReadOnlyList<Elements> companions,
            int companionMax,
            int spawnWeight)
        {
            Id = id;
            Ore = ore;
            Tier = tier;
            _baseAmounts = baseAmounts;
            Companions = companions;
            CompanionMax = companionMax;
            SpawnWeight = spawnWeight;
        }

        /// <summary>基础成分缓冲（铁 + 必带元素），生成时拷贝为独立工作缓冲再叠加伴生。</summary>
        private readonly int[]? _baseAmounts;

        /// <summary>配方主键（配置 id）。</summary>
        public string Id { get; }

        /// <summary>矿种；非矿石块为 null。</summary>
        public Ores? Ore { get; }

        /// <summary>配置的等级档；目录按它把配方分进等级候选池。</summary>
        public int Tier { get; }

        /// <summary>等级是否是可生成档（2 或 4）。</summary>
        public bool TierIsSpawnable => Tier is ChessboardTile.SmallTier or ChessboardTile.MediumTier;

        /// <summary>伴生元素；生成时每种按 0..<see cref="CompanionMax" /> 掷一次。</summary>
        public IReadOnlyList<Elements> Companions { get; }

        /// <summary>单种伴生元素的含量上限。</summary>
        public int CompanionMax { get; }

        /// <summary>阶段生成池里的权重；0 表示不直接生成。</summary>
        public int SpawnWeight { get; }

        /// <summary>从配置构建配方。</summary>
        /// <param name="config">配置行。</param>
        /// <exception cref="ArgumentException">枚举名无法解析时抛出。</exception>
        public static TileRecipe From(ChessboardTileConfig config)
        {
            var baseAmounts = new int[_elementCount];

            if (config.Iron > 0)
                baseAmounts[(int)Elements.Fe] = config.Iron;

            if (config.MustHaveAmount > 0)
                baseAmounts[(int)ParseElement(config.MustHave)] = config.MustHaveAmount;

            var companions = string.IsNullOrWhiteSpace(config.Companions)
                ? []
                : config.Companions
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(ParseElement)
                    .ToArray();

            return new TileRecipe(
                config.Id,
                ParseOre(config.Ore),
                config.Tier,
                baseAmounts.IndexOfAnyExcept(0) < 0 ? null : baseAmounts,
                companions,
                config.CompanionMax ?? 0,
                config.SpawnWeight);
        }

        /// <summary>按配方掷一块：独立缓冲装配（基础成分 + 每种伴生元素 0..<see cref="CompanionMax" />），由方块工厂收口不变量。</summary>
        /// <param name="random">随机源（只消费：每种伴生元素一次 Next）。</param>
        /// <param name="tier">块等级（由生成系统按 twoChance 决定）。</param>
        public ChessboardTile RollTile(Random random, int tier)
        {
            var buffer = new int[_elementCount];
            if (_baseAmounts is not null)
                _baseAmounts.AsSpan().CopyTo(buffer);

            foreach (var companion in Companions)
                buffer[(int)companion] = random.Next(CompanionMax + 1);

            return ChessboardTile.FromAmounts(tier, buffer);
        }

        private static Elements ParseElement(string name) =>
            Enum.TryParse<Elements>(name, ignoreCase: false, out var element)
                ? element
                : throw new ArgumentException($"Unknown element enum name: {name}", nameof(name));

        private static Ores? ParseOre(string? name) =>
            string.IsNullOrWhiteSpace(name)
                ? null
                : Enum.TryParse<Ores>(name, ignoreCase: false, out var ore)
                    ? ore
                    : throw new ArgumentException($"Unknown ore enum name: {name}", nameof(name));
    }
}

#pragma warning restore MA0048
