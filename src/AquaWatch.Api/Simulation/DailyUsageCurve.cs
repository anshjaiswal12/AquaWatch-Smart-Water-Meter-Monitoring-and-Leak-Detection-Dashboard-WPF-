namespace AquaWatch.Api.Simulation;

/// <summary>
/// A daily usage shape: a morning peak, an evening peak, and near-zero flow at night. It is a pure function of the local hour,
/// so it is easy to test. The numbers are a plausible model, not measured household data.
/// </summary>
public static class DailyUsageCurve
{
    /// <summary>Night window (local hours, inclusive start, exclusive end) where ordinary usage is almost zero.</summary>
    public const int NightStartHour = 0;

    /// <summary>End of the night window (exclusive).</summary>
    public const int NightEndHour = 5;

    /// <summary>
    /// Relative flow multiplier for a local time of day. Returns about 0.05 at night, about 0.6 during the day, and peaks near 7:30 and 19:30.
    /// </summary>
    /// <param name="localHour">Local hour with fractional minutes, for example 7.5 for 07:30.</param>
    public static double Multiplier(double localHour)
    {
        if (localHour >= NightStartHour && localHour < NightEndHour)
        {
            return 0.05;
        }

        var morning = 1.0 * Gaussian(localHour, mean: 7.5, sigma: 1.0);
        var evening = 1.2 * Gaussian(localHour, mean: 19.5, sigma: 1.2);
        return 0.6 + morning + evening;
    }

    private static double Gaussian(double x, double mean, double sigma)
    {
        var z = (x - mean) / sigma;
        return Math.Exp(-0.5 * z * z);
    }
}
