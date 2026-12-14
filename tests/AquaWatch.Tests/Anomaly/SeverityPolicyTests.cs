using AquaWatch.Core.Contracts;
using AquaWatch.Core.Anomaly;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Options;
using Xunit;

namespace AquaWatch.Tests.Anomaly;

public sealed class SeverityPolicyTests
{
    private static readonly AnomalyDetectionOptions Options = new() { SpikeStdDevMultiplier = 3 };

    private static AnomalyFinding Night(double ratio, int count) =>
        new(AlertType.NightTimeContinuousFlow, DateTime.UtcNow, DateTime.UtcNow, ratio, count);

    private static AnomalyFinding Spike(double deviations) =>
        new(AlertType.UsageSpike, DateTime.UtcNow, DateTime.UtcNow, deviations, 1);

    [Theory]
    [InlineData(1.0, 3, AlertSeverity.Low)]
    [InlineData(1.3, 3, AlertSeverity.Medium)]
    [InlineData(1.0, 6, AlertSeverity.Medium)]
    [InlineData(1.6, 3, AlertSeverity.High)]
    [InlineData(1.0, 12, AlertSeverity.High)]
    [InlineData(2.0, 12, AlertSeverity.Critical)]
    [InlineData(2.0, 11, AlertSeverity.High)]
    public void Map_NightFlow_UsesRatioAndDuration(double ratio, int count, AlertSeverity expected)
    {
        Assert.Equal(expected, SeverityPolicy.Map(Night(ratio, count), Options));
    }

    [Theory]
    [InlineData(4.0, AlertSeverity.Low)]
    [InlineData(5.0, AlertSeverity.Medium)]
    [InlineData(6.0, AlertSeverity.High)]
    [InlineData(9.0, AlertSeverity.Critical)]
    public void Map_UsageSpike_ScalesWithConfiguredMultiplier(double deviations, AlertSeverity expected)
    {
        Assert.Equal(expected, SeverityPolicy.Map(Spike(deviations), Options));
    }
}
