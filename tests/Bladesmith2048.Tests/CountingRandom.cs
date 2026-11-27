namespace Bladesmith2048.Tests;

/// <summary>带调用计数的固定随机源：验证「满盘不消耗随机数」这类消费行为。</summary>
internal sealed class CountingRandom(int next = 0, double nextDouble = 0.0) : Random
{
    public int Calls { get; private set; }

    public override int Next(int maxValue) { Calls++; return maxValue <= 0 ? 0 : next % maxValue; }

    public override double NextDouble() { Calls++; return nextDouble; }
}
