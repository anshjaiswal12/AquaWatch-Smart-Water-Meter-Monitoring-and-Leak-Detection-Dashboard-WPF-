using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Options;
using AquaWatch.Core.Services;

namespace AquaWatch.Core.Anomaly;

/// <summary>
/// Strategy: flags a possible leak when flow stays above the threshold for enough consecutive night-time readings.
/// A daytime or low reading breaks the run. The rule is pure: the same readings and options always give the same findings.
/// </summary>
public sealed class NightTimeContinuousFlowRule(AnomalyDetectionOptions options) : IAnomalyRule
{
    private readonly AnomalyDetectionOptions _options = options;
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZoneId);

    /// <inheritdoc />
    public AlertType Type => AlertType.NightTimeContinuousFlow;

    /// <inheritdoc />
    public IReadOnlyList<AnomalyFinding> Evaluate(IReadOnlyList<Reading> readings)
    {
        var findings = new List<AnomalyFinding>();
        var runStart = -1;

        // The extra iteration at Count closes a run that reaches the end of the list.
        for (var i = 0; i <= readings.Count; i++)
        {
            var qualifies = i < readings.Count
                && IsNight(readings[i].TimestampUtc)
                && readings[i].FlowRateLitresPerMinute > _options.NightFlowThresholdLitresPerMinute;

            if (qualifies)
            {
                runStart = runStart < 0 ? i : runStart;
                continue;
            }

            if (runStart >= 0)
            {
                var length = i - runStart;
                if (length >= _options.MinConsecutiveNightReadings)
                {
                    findings.Add(Describe(readings, runStart, i - 1));
                }

                runStart = -1;
            }
        }

        return findings;
    }

    private AnomalyFinding Describe(IReadOnlyList<Reading> readings, int first, int last)
    {
        var run = readings.Skip(first).Take(last - first + 1).ToList();
        var averageFlow = run.Average(r => r.FlowRateLitresPerMinute);

        // Magnitude is how many times the threshold the average night flow was.
        return new AnomalyFinding(
            Type,
            AsUtc(run[0].TimestampUtc),
            AsUtc(run[^1].TimestampUtc),
            averageFlow / _options.NightFlowThresholdLitresPerMinute,
            run.Count);
    }

    /// <summary>True when the local hour is inside the night window. The start is inclusive and the end is exclusive. The window may cross midnight.</summary>
    private bool IsNight(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), _timeZone);
        var hour = local.Hour;
        var start = _options.NightWindowStartHour;
        var end = _options.NightWindowEndHour;

        return start <= end
            ? hour >= start && hour < end
            : hour >= start || hour < end;
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
