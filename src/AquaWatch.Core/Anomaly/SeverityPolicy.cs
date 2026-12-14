using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Options;

namespace AquaWatch.Core.Anomaly;

/// <summary>
/// The one place where anomaly findings become severities. Keep all severity thresholds here, so they are easy to review and test.
/// <list type="bullet">
/// <item><description>Night flow: <c>Magnitude</c> is average flow divided by the threshold, and <c>ReadingCount</c> is the run length.</description></item>
/// <item><description>Usage spike: <c>Magnitude</c> is the number of standard deviations above the baseline mean, relative to the configured multiplier.</description></item>
/// </list>
/// </summary>
public static class SeverityPolicy
{
    /// <summary>Maps a finding to a severity.</summary>
    /// <param name="finding">The finding from a rule.</param>
    /// <param name="options">Options the finding was produced with. Spike severity scales with the configured multiplier.</param>
    public static AlertSeverity Map(AnomalyFinding finding, AnomalyDetectionOptions options) => finding.Type switch
    {
        AlertType.NightTimeContinuousFlow => MapNightFlow(finding.Magnitude, finding.ReadingCount),
        AlertType.UsageSpike => MapSpike(finding.Magnitude, options.SpikeStdDevMultiplier),
        _ => throw new ArgumentOutOfRangeException(nameof(finding), finding.Type, "No severity mapping for this alert type."),
    };

    /// <summary>
    /// Night flow. Critical: at least twice the threshold for 12 or more readings. High: at least 1.5x, or 12 or more readings.
    /// Medium: at least 1.2x, or 6 or more readings. Low: anything else that was flagged.
    /// </summary>
    private static AlertSeverity MapNightFlow(double ratioToThreshold, int readingCount)
    {
        if (ratioToThreshold >= 2.0 && readingCount >= 12)
        {
            return AlertSeverity.Critical;
        }

        if (ratioToThreshold >= 1.5 || readingCount >= 12)
        {
            return AlertSeverity.High;
        }

        if (ratioToThreshold >= 1.2 || readingCount >= 6)
        {
            return AlertSeverity.Medium;
        }

        return AlertSeverity.Low;
    }

    /// <summary>
    /// Usage spike, scaled by the configured multiplier k. Critical at 3k or more standard deviations, High at 2k, Medium at 1.5k, Low below that.
    /// </summary>
    private static AlertSeverity MapSpike(double standardDeviations, double multiplier)
    {
        if (standardDeviations >= 3 * multiplier)
        {
            return AlertSeverity.Critical;
        }

        if (standardDeviations >= 2 * multiplier)
        {
            return AlertSeverity.High;
        }

        if (standardDeviations >= 1.5 * multiplier)
        {
            return AlertSeverity.Medium;
        }

        return AlertSeverity.Low;
    }
}
