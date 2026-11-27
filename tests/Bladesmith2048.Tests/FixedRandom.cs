namespace Bladesmith2048.Tests;

/// <summary>
///     可预测的随机源：下标固定为 <paramref name="next" />，掷点固定为 <paramref name="nextDouble" />。
/// </summary>
internal sealed class FixedRandom(int next = 0, double nextDouble = 0.0) : Random
{
    public override int Next(int maxValue) => maxValue <= 0 ? 0 : next % maxValue;

    public override double NextDouble() => nextDouble;
}
