using System.Numerics;

namespace CCDailyGoal;

internal static class GoalBar
{
    internal static readonly Vector4 Red = new(1f, .20f, .24f, 1f);
    internal static readonly Vector4 Green = new(.16f, .95f, .42f, 1f);
    internal static readonly Vector4 Pink = new(1f, .32f, .72f, 1f);

    internal static (float Fraction, Vector4 Color) Style(int current, int target)
    {
        if (target <= 0 || current <= 0) return (0, Red);
        if (current >= target) return (1, Pink);
        var fraction = Math.Min((float)current / target, MathF.BitDecrement(1f));
        if (fraction >= .9f) return (fraction, Green);
        var gold = new Vector4(1f, .83f, .18f, 1f);
        return (fraction, fraction < .5f
            ? Vector4.Lerp(Red, gold, fraction * 2)
            : Vector4.Lerp(gold, Green, Math.Min(1, (fraction - .5f) * 2.5f)));
    }
}
