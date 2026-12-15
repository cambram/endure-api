namespace Endure.Application.Modules.Xp;

internal static class ActivityCap
{
    internal static double Capped(double v, double cap, double tail)
    {
        if (v <= 0)
        {
            return 0;
        }

        if (cap <= 0)
        {
            return v;
        }

        if (v <= cap)
        {
            return v;
        }

        if (tail <= 0)
        {
            return cap;
        }

        var cappedValue = cap + tail * (1 - Math.Exp(-(v - cap) / tail));

        return cappedValue;
    }
}
