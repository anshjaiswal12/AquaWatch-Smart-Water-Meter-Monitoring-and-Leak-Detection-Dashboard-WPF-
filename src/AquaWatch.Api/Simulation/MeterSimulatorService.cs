using AquaWatch.Api.Configuration;
using AquaWatch.Core.Simulation;
using AquaWatch.Core.Time;
using Microsoft.Extensions.Options;

namespace AquaWatch.Api.Simulation;

/// <summary>
/// Background loop that stands in for a third-party metering system. Every tick it produces one reading per meter in
/// <see cref="SimulatedFleet"/> and stores them. Simulated time advances at <see cref="SimulatorOptions.SimulationSpeed"/>
/// times real time, so a night of behavior can be watched in minutes.
/// </summary>
public sealed class MeterSimulatorService(
    IOptions<SimulatorOptions> options,
    ReadingGenerator generator,
    IReadingStore store,
    IClock clock,
    ILogger<MeterSimulatorService> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("Meter simulator is disabled by configuration");
            return;
        }

        var realStart = clock.UtcNow;
        var simulatedStart = settings.SimulationStartUtc?.UtcDateTime ?? realStart;
        var simulatedInterval = TimeSpan.FromSeconds(settings.IntervalSeconds * settings.SimulationSpeed);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.IntervalSeconds));

        logger.LogInformation(
            "Meter simulator started: {MeterCount} meters, one tick every {IntervalSeconds}s, speed x{SimulationSpeed}",
            SimulatedFleet.Meters.Count,
            settings.IntervalSeconds,
            settings.SimulationSpeed);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var realElapsed = clock.UtcNow - realStart;
                var simulatedNow = simulatedStart + TimeSpan.FromTicks((long)(realElapsed.Ticks * settings.SimulationSpeed));

                var batch = SimulatedFleet.Meters
                    .Select(meter => generator.Generate(meter, simulatedNow, simulatedInterval))
                    .ToList();
                store.Add(batch);

                logger.LogDebug("Stored {ReadingCount} readings at simulated {SimulatedUtc:O}", batch.Count, simulatedNow);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Meter simulator stopped");
        }
    }
}
