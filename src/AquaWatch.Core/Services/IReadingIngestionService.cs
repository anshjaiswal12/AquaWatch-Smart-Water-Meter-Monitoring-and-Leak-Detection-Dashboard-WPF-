using AquaWatch.Core.Contracts;

namespace AquaWatch.Core.Services;

/// <summary>
/// Pulls new readings from the feed, stores them, runs anomaly detection, and saves new alerts.
/// Implemented as a background service in Step 8.
/// </summary>
public interface IReadingIngestionService
{
    /// <summary>Runs one ingestion pass and reports what it stored.</summary>
    Task<IngestionResult> IngestNewReadingsAsync(CancellationToken cancellationToken = default);
}
