using AquaWatch.Api.Configuration;
using AquaWatch.Api.Simulation;
using AquaWatch.Core.Simulation;
using Microsoft.Extensions.Options;
using Xunit;

namespace AquaWatch.Tests.Api;

public sealed class ReadingGeneratorTests
{
    private static readonly DateTime Night = new(2026, 1, 10, 2, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Evening = new(2026, 1, 10, 19, 30, 0, DateTimeKind.Utc);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    private static SimulatorOptions Options(int? seed = 42, double spikeProbability = 0) => new()
    {
        Seed = seed,
        SpikeProbability = spikeProbability,
        TimeZoneId = "UTC",
    };


    private static IOptions<SimulatorOptions> Wrap(SimulatorOptions options) => Microsoft.Extensions.Options.Options.Create(options);

    private static SimulatedMeterSeed Meter(string serial) => SimulatedFleet.Meters.Single(m => m.SerialNumber == serial);

    [Fact]
    public void Generate_SameSeed_ProducesIdenticalReadings()
    {
        var first = new ReadingGenerator(Wrap(Options(seed: 42)));
        var second = new ReadingGenerator(Wrap(Options(seed: 42)));

        var a = SimulatedFleet.Meters.Select(m => first.Generate(m, Evening, FiveMinutes)).ToList();
        var b = SimulatedFleet.Meters.Select(m => second.Generate(m, Evening, FiveMinutes)).ToList();

        Assert.Equal(a, b);
    }

    [Fact]
    public void Generate_LeakingMeterAtNight_HasConstantFlowAboveLeakThreshold()
    {
        var options = Options(spikeProbability: 0);
        var generator = new ReadingGenerator(Wrap(options));

        var flows = Enumerable.Range(0, 30)
            .Select(i => generator.Generate(Meter("AQ-1003"), Night.AddMinutes(i * 5), FiveMinutes).FlowRateLitresPerMinute)
            .ToList();

        // The leak flow is 2.5 L/min with about +/-5% noise, so every value stays in a tight band above the 2.0 L/min night threshold.
        Assert.All(flows, flow => Assert.InRange(flow, 2.3, 2.7));
    }

    [Fact]
    public void Generate_NormalMeterAtNight_StaysBelowLeakThreshold()
    {
        var generator = new ReadingGenerator(Wrap(Options(spikeProbability: 0)));

        // 20 readings of 5 minutes from 02:00 end at about 03:35, which keeps every reading inside the night window (00:00-05:00).
        var flows = Enumerable.Range(0, 20)
            .Select(i => generator.Generate(Meter("AQ-1001"), Night.AddMinutes(i * 5), FiveMinutes).FlowRateLitresPerMinute)
            .ToList();

        Assert.All(flows, flow => Assert.True(flow < 2.0, $"night flow {flow} should be below the leak threshold"));
    }

    [Fact]
    public void Generate_WithCertainSpike_MultipliesFlowByTwelve()
    {
        var calm = new ReadingGenerator(Wrap(Options(seed: 7, spikeProbability: 0)));
        var spiky = new ReadingGenerator(Wrap(Options(seed: 7, spikeProbability: 1)));

        var normal = calm.Generate(Meter("AQ-1001"), Evening, FiveMinutes).FlowRateLitresPerMinute;
        var spike = spiky.Generate(Meter("AQ-1001"), Evening, FiveMinutes).FlowRateLitresPerMinute;

        // Rounding to two decimals can move the result by up to 0.06 after the x12 multiplier, so allow 0.1.
        Assert.InRange(spike, normal * 12 - 0.1, normal * 12 + 0.1);
    }

    [Fact]
    public void Generate_VolumeEqualsFlowTimesInterval()
    {
        var generator = new ReadingGenerator(Wrap(Options(spikeProbability: 0)));

        var reading = generator.Generate(Meter("AQ-1001"), Evening, FiveMinutes);

        // The generator multiplies the unrounded flow, then rounds both values. Allow the rounding error of the flow times 5 minutes.
        Assert.InRange(reading.VolumeLitres, reading.FlowRateLitresPerMinute * 5 - 0.03, reading.FlowRateLitresPerMinute * 5 + 0.03);
    }

    [Fact]
    public void DailyUsageCurve_NightIsNearZeroAndEveningPeakIsHigher()
    {
        var night = DailyUsageCurve.Multiplier(3);
        var midday = DailyUsageCurve.Multiplier(13);
        var evening = DailyUsageCurve.Multiplier(19.5);

        Assert.True(night < 0.1);
        Assert.True(evening > midday);
    }
}
