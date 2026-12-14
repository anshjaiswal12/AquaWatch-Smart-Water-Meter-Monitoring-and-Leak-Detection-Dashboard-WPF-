using AquaWatch.Core.Contracts;

namespace AquaWatch.Core.Services;

/// <summary>
/// Reads meters and readings from the third-party feed. The implementation calls the Api over HTTP.
/// Dependency Inversion: ingestion depends on this interface, not on HttpClient.
/// </summary>
public interface IMeterFeedClient
{
    /// <summary>Fetches the list of meters the feed knows about.</summary>
    Task<IReadOnlyList<SimulatedMeterDto>> GetFleetAsync(CancellationToken cancellationToken = default);

    /// <summary>Fetches readings newer than <paramref name="sinceUtc"/>, or the feed's default window when null.</summary>
    Task<IReadOnlyList<MeterReadingDto>> GetReadingsSinceAsync(DateTime? sinceUtc, CancellationToken cancellationToken = default);
}
