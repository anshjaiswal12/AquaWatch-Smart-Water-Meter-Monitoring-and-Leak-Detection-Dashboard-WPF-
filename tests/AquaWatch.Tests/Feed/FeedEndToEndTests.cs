using AquaWatch.Api.Simulation;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Feed;
using AquaWatch.Core.Models;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using AquaWatch.Tests.Api;
using AquaWatch.Tests.Data;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace AquaWatch.Tests.Feed;

/// <summary>
/// Runs the real Api in-process, the real feed client over HTTP, the real ingestion service, and SQLite.
/// It proves the sync path end to end on any machine, without the WPF UI.
/// </summary>
public sealed class FeedEndToEndTests : IDisposable
{
    private static readonly DateTime T0 = new(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc);

    private readonly MeterFeedApiFactory _api = new();
    private readonly SqliteDataFixture _db = new();

    public void Dispose()
    {
        _api.Dispose();
        _db.Dispose();
    }

    [Fact]
    public async Task Sync_StoresFeedReadings_AndAPassAgainStoresNoDuplicates()
    {
        // The simulator is off in tests, so the test puts readings into the Api's store itself.
        var store = _api.Services.GetRequiredService<IReadingStore>();
        store.Add(
        [
            new MeterReadingDto("AQ-1001", T0, 1.0, 0.5),
            new MeterReadingDto("AQ-1001", T0.AddMinutes(5), 1.1, 0.6),
            new MeterReadingDto("AQ-1001", T0.AddMinutes(10), 1.2, 0.7),
        ]);

        var http = _api.CreateClient();
        http.DefaultRequestHeaders.Add("X-Api-Key", MeterFeedApiFactory.TestApiKey);
        var ingestion = new ReadingIngestionService(
            new MeterFeedClient(http),
            _db.Meters,
            _db.Readings,
            NoAlerts(),
            new FixedClock(T0.AddHours(1)));

        var first = await ingestion.IngestNewReadingsAsync();
        var second = await ingestion.IngestNewReadingsAsync();

        Assert.Equal(3, first.ReadingsStored);
        Assert.Equal(0, first.UnknownMeterReadings);
        Assert.Equal(0, second.ReadingsStored);

        var meter = await _db.Meters.GetBySerialNumberAsync("AQ-1001");
        var stored = await _db.Readings.GetByMeterInRangeAsync(meter!.Id, T0.AddDays(-1), T0.AddDays(1));
        Assert.Equal(3, stored.Count);
        Assert.Equal(T0.AddMinutes(10), meter.LastReadingAt);
    }

    [Fact]
    public async Task Sync_ReadingsFromUnregisteredSerials_AreCountedNotStored()
    {
        var store = _api.Services.GetRequiredService<IReadingStore>();
        store.Add([new MeterReadingDto("AQ-9999", T0, 1.0, 0.5)]);

        var http = _api.CreateClient();
        http.DefaultRequestHeaders.Add("X-Api-Key", MeterFeedApiFactory.TestApiKey);
        var ingestion = new ReadingIngestionService(new MeterFeedClient(http), _db.Meters, _db.Readings, NoAlerts(), new FixedClock(T0));

        var result = await ingestion.IngestNewReadingsAsync();

        Assert.Equal(0, result.ReadingsStored);
        Assert.Equal(1, result.UnknownMeterReadings);
    }

    [Fact]
    public async Task Sync_WithoutTheApiKey_IsRejectedAsUnauthorized()
    {
        var ingestion = new ReadingIngestionService(
            new MeterFeedClient(_api.CreateClient()),
            _db.Meters,
            _db.Readings,
            NoAlerts(),
            new FixedClock(T0));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ingestion.IngestNewReadingsAsync());
    }

    private static IAnomalyDetectionService NoAlerts()
    {
        var anomalies = new Mock<IAnomalyDetectionService>();
        anomalies.Setup(a => a.DetectAsync(It.IsAny<Meter>(), It.IsAny<IReadOnlyList<Reading>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return anomalies.Object;
    }

    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}
