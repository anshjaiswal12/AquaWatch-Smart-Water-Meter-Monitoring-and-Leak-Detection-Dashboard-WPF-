using AquaWatch.Core.Options;
using AquaWatch.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AquaWatch.UI.Services;

/// <summary>
/// Background service that syncs from the feed on a timer. It runs one pass immediately, then one every
/// <see cref="MeterFeedOptions.PollingIntervalSeconds"/>. Each pass gets its own DI scope, so the typed HTTP client is
/// never captured by a long-lived singleton (which would keep a stale connection).
/// </summary>
public sealed class ReadingIngestionWorker(
    IServiceScopeFactory scopes,
    IOptions<MeterFeedOptions> options,
    IFeedStatusMonitor status,
    ILogger<ReadingIngestionWorker> logger) : BackgroundService
{
    /// <summary>After this many failures in a row, the status becomes Offline. Until then it is Retrying.</summary>
    public const int OfflineAfterFailures = 3;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.PollingIntervalSeconds));
        using var timer = new PeriodicTimer(interval);
        var consecutiveFailures = 0;

        try
        {
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var ingestion = scope.ServiceProvider.GetRequiredService<IReadingIngestionService>();
                    var result = await ingestion.IngestNewReadingsAsync(stoppingToken);

                    consecutiveFailures = 0;
                    status.ReportSuccess(result.SyncedAtUtc);
                    logger.LogInformation(
                        "Feed sync: {Stored} readings stored, {Unknown} from unknown serials, {Alerts} alerts raised.",
                        result.ReadingsStored,
                        result.UnknownMeterReadings,
                        result.AlertsRaised);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    consecutiveFailures++;
                    status.ReportFailure(consecutiveFailures, OfflineAfterFailures);
                    logger.LogWarning(exception, "Feed sync failed ({Failures} in a row).", consecutiveFailures);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }
}
