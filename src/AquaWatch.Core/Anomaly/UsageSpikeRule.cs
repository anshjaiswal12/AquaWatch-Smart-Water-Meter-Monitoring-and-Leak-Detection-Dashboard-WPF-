using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Options;
using AquaWatch.Core.Services;

namespace AquaWatch.Core.Anomaly;

/// <summary>
/// Strategy: flags a reading whose volume is far above the mean of the previous window of readings.
/// "Far above" means more than <c>SpikeStdDevMultiplier</c> standard deviations above the mean, and at least <c>MinimumSpikeVolumeLitres</c>.
/// </summary>
public sealed class UsageSpikeRule(AnomalyDetectionOptions options) : IAnomalyRule
{
    /// <summary>
    /// Smallest standard deviation used for the test, as a fraction of the mean. A perfectly flat baseline would otherwise give a
    /// zero deviation and turn every small change into a spike.
    /// </summary>
    public const double FlatBaselineFloor = 0.05;

    private readonly AnomalyDetectionOptions _options = options;

    /// <inheritdoc />
    public AlertType Type => AlertType.UsageSpike;

    /// <inheritdoc />
    public IReadOnlyList<AnomalyFinding> Evaluate(IReadOnlyList<Reading> readings)
    {
        var window = _options.SpikeWindowSize;
        var findings = new List<AnomalyFinding>();

        for (var i = window; i < readings.Count; i++)
        {
            var baseline = new double[window];
            for (var j = 0; j < window; j++)
            {
                baseline[j] = readings[i - window + j].VolumeLitres;
            }

            var mean = baseline.Average();
            var deviation = Math.Max(
                Math.Max(StandardDeviation(baseline, mean), mean * FlatBaselineFloor),
                double.Epsilon);

            var volume = readings[i].VolumeLitres;
            var limit = mean + _options.SpikeStdDevMultiplier * deviation;

            if (volume >= _options.MinimumSpikeVolumeLitres && volume > limit)
            {
                // Magnitude is the number of standard deviations above the baseline mean.
                var timestamp = DateTime.SpecifyKind(readings[i].TimestampUtc, DateTimeKind.Utc);
                findings.Add(new AnomalyFinding(Type, timestamp, timestamp, (volume - mean) / deviation, 1));
            }
        }

        return findings;
    }

    private static double StandardDeviation(double[] values, double mean)
    {
        var sumOfSquares = values.Sum(v => (v - mean) * (v - mean));
        return Math.Sqrt(sumOfSquares / values.Length);
    }
}
