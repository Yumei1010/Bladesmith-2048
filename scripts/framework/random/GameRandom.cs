using GFramework.Core.Abstractions.Utility;

namespace Bladesmith2048.scripts.framework.random;

/// <summary>
///     全局随机源：默认不可预测，重设种子后整局可复现。
/// </summary>
/// <remarks>
///     注册为 Utility 而不是 System：它没有业务生命周期，只是被生成等系统取用的随机源。
///     <see cref="Reseed" /> 之后所有经 <see cref="Random" /> 取数的行为都会得到同一序列。
/// </remarks>
public sealed class GameRandom : IUtility
{
    private Random _random = Random.Shared;

    /// <summary>当前随机源。</summary>
    public Random Random => _random;

    /// <summary>用指定种子重建随机源。</summary>
    /// <param name="seed">随机种子。</param>
    public void Reseed(int seed) => _random = new Random(seed);

    /// <summary>切回不可预测的共享随机源。</summary>
    public void UseShared() => _random = Random.Shared;
}
