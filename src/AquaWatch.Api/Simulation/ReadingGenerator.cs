using AquaWatch.Api.Configuration;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Simulation;
using Microsoft.Extensions.Options;

namespace AquaWatch.Api.Simulation;

/// <summary>
/// Creates one simulated reading per meter. The Strategy here is "a meter behaves normally, leaks, or spikes".
/// Randomness comes from one seeded <see cref="Random"/>, so with a fixed seed the output is reproducible.
/// This class is not thread-safe, and only the simulator's single background loop calls it.
/// </summary>
public sealed class ReadingGenerator
{
    private readonly SimulatorOptions _options;
    private readonly Random _random;
    private readonly TimeZoneInfo _timeZone;
    private readonly IReadOnlyDictionary<string, double> _meterFactors;
    private readonly HashSet<string> _leakingSerials;

    /// <summary>Creates the generator and assigns each meter a stable per-meter base consumption factor.</summary>
    public ReadingGenerator(IOptions<SimulatorOptions> options)
    {
        _options = options.Value;
        _random = _options.Seed is { } seed ? new Random(seed) : new Random();
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        _leakingSerials = new HashSet<string>(_options.LeakingSerialNumbers, StringComparer.Ordinal);

        // Each meter gets a factor between 0.7 and 1.3, so households differ but stay in a realistic range.
        _meterFactors = SimulatedFleet.Meters.ToDictionary(
            m => m.SerialNumber,
            _ => 0.7 + 0.6 * _random.NextDouble(),
            StringComparer.Ordinal);
    }

    /// <summary>Generates one reading for a meter at a simulated time.</summary>
    /// <param name="meter">The meter to generate for.</param>
    /// <param name="simulatedUtc">Simulated timestamp of the reading, in UTC.</param>
    /// <param name="interval">Simulated time covered by the reading. Volume is flow multiplied by this interval.</param>
    public MeterReadingDto Generate(SimulatedMeterSeed meter, DateTime simulatedUtc, TimeSpan interval)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(simulatedUtc, DateTimeKind.Utc), _timeZone);
        var localHour = local.Hour + local.Minute / 60.0;
        var isLeaking = _leakingSerials.Contains(meter.SerialNumber);
        var isNight = localHour >= DailyUsageCurve.NightStartHour && localHour < DailyUsageCurve.NightEndHour;

        double flow;
        if (isLeaking && isNight)
        {
            // A leak shows as a constant flow at night, with only small noise.
            flow = _options.LeakFlowLitresPerMinute * (0.95 + 0.1 * _random.NextDouble());
        }
        else
        {
            var baseFlow = _options.BaseFlowLitresPerMinute * _meterFactors[meter.SerialNumber];
            flow = baseFlow * DailyUsageCurve.Multiplier(localHour) * (0.9 + 0.2 * _random.NextDouble());
        }

        // The draw happens for every meter so the random sequence does not depend on which meters leak.
        var spikeRoll = _random.NextDouble();
        if (!isLeaking && spikeRoll < _options.SpikeProbability)
        {
            flow *= 12;
        }

        var volume = flow * interval.TotalMinutes;
        return new MeterReadingDto(
            meter.SerialNumber,
            simulatedUtc,
            Math.Round(volume, 2),
            Math.Round(flow, 2));
    }
}
