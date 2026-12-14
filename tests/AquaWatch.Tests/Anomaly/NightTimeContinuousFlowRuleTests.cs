using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Options;
using Xunit;

namespace AquaWatch.Tests.Anomaly;

public sealed class NightTimeContinuousFlowRuleTests
{
    // Defaults: night 00:00-05:00 UTC, threshold 2.0 L/min, 3 consecutive readings.
    private static NightTimeContinuousFlowRule Rule(Action<AnomalyDetectionOptions>? configure = null)
    {
        var options = new AnomalyDetectionOptions { TimeZoneId = "UTC" };
        configure?.Invoke(options);
        return new NightTimeContinuousFlowRule(options);
    }

    private static DateTime At(int hour, int minute = 0) => ReadingBuilder.Day.AddHours(hour).AddMinutes(minute);

    [Fact]
    public void Evaluate_NormalNightFlow_ReturnsNoFindings()
    {
        var readings = ReadingBuilder.Series(At(1), 10, flow: 0.3, volume: 1.5);

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_FlowExactlyAtThreshold_ReturnsNoFindings()
    {
        var readings = ReadingBuilder.Series(At(1), 10, flow: 2.0, volume: 10);

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_FlowJustAboveThresholdForMinimumRun_ReturnsOneFinding()
    {
        var readings = ReadingBuilder.Series(At(1), 3, flow: 2.01, volume: 10);

        var finding = Assert.Single(Rule().Evaluate(readings));
        Assert.Equal(3, finding.ReadingCount);
        Assert.Equal(At(1), finding.StartUtc);
        Assert.Equal(At(1, 10), finding.EndUtc);
    }

    [Fact]
    public void Evaluate_RunShorterThanMinimum_ReturnsNoFindings()
    {
        var readings = ReadingBuilder.Series(At(1), 2, flow: 5, volume: 25);

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_HighFlowInDaytime_ReturnsNoFindings()
    {
        var readings = ReadingBuilder.Series(At(12), 10, flow: 5, volume: 25);

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_NightWindowStartIsInclusive()
    {
        var readings = ReadingBuilder.Series(At(0), 3, flow: 5, volume: 25);

        Assert.Single(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_NightWindowEndIsExclusive()
    {
        // 04:55 is night, but 05:00 and 05:05 are not, so the run has length 1 and no finding is raised.
        var readings = ReadingBuilder.Concat(
            ReadingBuilder.Series(At(4, 55), 1, flow: 5, volume: 25),
            ReadingBuilder.Series(At(5), 2, flow: 5, volume: 25));

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_LowReadingBreaksTheRun()
    {
        var readings = ReadingBuilder.Concat(
            ReadingBuilder.Series(At(1), 2, flow: 5, volume: 25),
            ReadingBuilder.Series(At(1, 10), 1, flow: 0.3, volume: 1.5),
            ReadingBuilder.Series(At(1, 15), 2, flow: 5, volume: 25));

        Assert.Empty(Rule().Evaluate(readings));
    }

    [Fact]
    public void Evaluate_TwoSeparateRuns_ReturnsTwoFindings()
    {
        var readings = ReadingBuilder.Concat(
            ReadingBuilder.Series(At(1), 3, flow: 5, volume: 25),
            ReadingBuilder.Series(At(1, 30), 1, flow: 0.3, volume: 1.5),
            ReadingBuilder.Series(At(2), 4, flow: 5, volume: 25));

        var findings = Rule().Evaluate(readings);

        Assert.Equal(2, findings.Count);
        Assert.Equal(3, findings[0].ReadingCount);
        Assert.Equal(4, findings[1].ReadingCount);
    }

    [Fact]
    public void Evaluate_WindowCrossingMidnight_FlagsLateNightReadings()
    {
        var options = new AnomalyDetectionOptions { TimeZoneId = "UTC", NightWindowStartHour = 22, NightWindowEndHour = 5 };
        var readings = ReadingBuilder.Series(At(23), 3, flow: 5, volume: 25);

        Assert.Single(new NightTimeContinuousFlowRule(options).Evaluate(readings));
    }

    [Fact]
    public void Evaluate_EmptyInput_ReturnsNoFindings()
    {
        Assert.Empty(Rule().Evaluate([]));
    }
}
