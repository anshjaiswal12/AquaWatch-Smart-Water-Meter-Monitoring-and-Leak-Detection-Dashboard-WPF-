using AquaWatch.Core.Contracts;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Time;

namespace AquaWatch.Core.Services;

/// <summary>
/// One ingestion pass: fetch new readings, keep only the ones that are newer than what each meter already has, store them,
/// run anomaly detection on the meters that changed, and move each meter's LastReadingAt forward.
/// Dependencies are interfaces, so the whole pass is tested with fakes.
/// </summary>
public sealed class ReadingIngestionService(
    IMeterFeedClient feed,
    IMeterRepository meters,
    IReadingRepository readings,
    IAnomalyDetectionService anomalies,
    IClock clock) : IReadingIngestionService
{
    /// <summary>How much history to pass to anomaly detection for each changed meter.</summary>
    public static readonly TimeSpan AnalysisWindow = TimeSpan.FromHours(24);

    /// <inheritdoc />
    public async Task<IngestionResult> IngestNewReadingsAsync(CancellationToken cancellationToken = default)
    {
        // The newest stored reading per meter. Anything at or before it is a duplicate.
        var latestPerMeter = (await readings.GetLatestPerMeterAsync(cancellationToken))
            .ToDictionary(r => r.MeterId, r => r.TimestampUtc);

        // Ask for everything since the oldest per-meter cursor, so no meter misses data. Duplicates are filtered below.
        DateTime? since = latestPerMeter.Count == 0 ? null : latestPerMeter.Values.Min();
        var incoming = await feed.GetReadingsSinceAsync(since, cancellationToken);

        var metersBySerial = (await meters.GetAllAsync(cancellationToken))
            .ToDictionary(m => m.SerialNumber, StringComparer.OrdinalIgnoreCase);

        var toStore = new List<Reading>();
        var unknown = 0;
        foreach (var dto in incoming.OrderBy(r => r.TimestampUtc))
        {
            if (!metersBySerial.TryGetValue(dto.SerialNumber, out var meter))
            {
                unknown++;
                continue;
            }

            if (latestPerMeter.TryGetValue(meter.Id, out var latest) && dto.TimestampUtc <= latest)
            {
                continue;
            }

            toStore.Add(new Reading
            {
                MeterId = meter.Id,
                TimestampUtc = dto.TimestampUtc,
                VolumeLitres = dto.VolumeLitres,
                FlowRateLitresPerMinute = dto.FlowRateLitresPerMinute,
            });
        }

        var alertsRaised = 0;
        if (toStore.Count > 0)
        {
            await readings.AddRangeAsync(toStore, cancellationToken);

            foreach (var group in toStore.GroupBy(r => r.MeterId))
            {
                var meter = metersBySerial.Values.First(m => m.Id == group.Key);
                var newest = group.Max(r => r.TimestampUtc);

                await meters.SetLastReadingAsync(meter.Id, newest, cancellationToken);

                var window = await readings.GetByMeterInRangeAsync(
                    meter.Id,
                    newest - AnalysisWindow,
                    newest.AddSeconds(1),
                    cancellationToken);

                alertsRaised += (await anomalies.DetectAsync(meter, window, cancellationToken)).Count;
            }
        }

        return new IngestionResult(toStore.Count, unknown, alertsRaised, clock.UtcNow);
    }
}
