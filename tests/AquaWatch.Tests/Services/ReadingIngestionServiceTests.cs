using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using Moq;
using Xunit;

namespace AquaWatch.Tests.Services;

public sealed class ReadingIngestionServiceTests
{
    private static readonly DateTime T0 = new(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IMeterFeedClient> _feed = new();
    private readonly Mock<IMeterRepository> _meters = new();
    private readonly Mock<IReadingRepository> _readings = new();
    private readonly Mock<IAnomalyDetectionService> _anomalies = new();
    private readonly Mock<IClock> _clock = new();

    public ReadingIngestionServiceTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _meters.Setup(m => m.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Meter { Id = 1, SerialNumber = "AQ-1001" }, new Meter { Id = 2, SerialNumber = "AQ-1002" }]);
        _readings.Setup(r => r.GetByMeterInRangeAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _anomalies.Setup(a => a.DetectAsync(It.IsAny<Meter>(), It.IsAny<IReadOnlyList<Reading>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private ReadingIngestionService Build() =>
        new(_feed.Object, _meters.Object, _readings.Object, _anomalies.Object, _clock.Object);

    [Fact]
    public async Task NewReadings_AreStored_AndLastReadingMovesForward()
    {
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Reading { MeterId = 1, TimestampUtc = T0 }]);
        _feed.Setup(f => f.GetReadingsSinceAsync(T0, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MeterReadingDto("AQ-1001", T0.AddMinutes(5), 1.2, 0.3), new MeterReadingDto("AQ-1001", T0.AddMinutes(10), 1.1, 0.2)]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(2, result.ReadingsStored);
        Assert.Equal(0, result.UnknownMeterReadings);
        Assert.Equal(Now, result.SyncedAtUtc);
        _readings.Verify(r => r.AddRangeAsync(It.Is<IReadOnlyCollection<Reading>>(list => list.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
        _meters.Verify(m => m.SetLastReadingAsync(1, T0.AddMinutes(10), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DuplicatesAtOrBeforeTheStoredCursor_AreSkipped()
    {
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Reading { MeterId = 1, TimestampUtc = T0.AddMinutes(10) }]);
        _feed.Setup(f => f.GetReadingsSinceAsync(It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MeterReadingDto("AQ-1001", T0.AddMinutes(10), 1, 1), new MeterReadingDto("AQ-1001", T0.AddMinutes(5), 1, 1)]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(0, result.ReadingsStored);
        _readings.Verify(r => r.AddRangeAsync(It.IsAny<IReadOnlyCollection<Reading>>(), It.IsAny<CancellationToken>()), Times.Never);
        _meters.Verify(m => m.SetLastReadingAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnregisteredSerials_AreCountedAndSkipped()
    {
        _feed.Setup(f => f.GetReadingsSinceAsync(It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MeterReadingDto("AQ-9999", T0, 1, 1), new MeterReadingDto("AQ-1002", T0, 1, 1)]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(1, result.UnknownMeterReadings);
        Assert.Equal(1, result.ReadingsStored);
    }

    [Fact]
    public async Task NoStoredReadings_RequestsTheFeedDefaultWindow()
    {
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _feed.Setup(f => f.GetReadingsSinceAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(0, result.ReadingsStored);
        _feed.Verify(f => f.GetReadingsSinceAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AlertsRaisedByAnomalyDetection_AreCounted()
    {
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _feed.Setup(f => f.GetReadingsSinceAsync(It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MeterReadingDto("AQ-1001", T0, 1, 1)]);
        _anomalies.Setup(a => a.DetectAsync(It.IsAny<Meter>(), It.IsAny<IReadOnlyList<Reading>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Alert { MeterId = 1, Type = AlertType.UsageSpike, Severity = AlertSeverity.Low, Message = "x", DetectedAtUtc = T0 }]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(1, result.AlertsRaised);
    }

    [Fact]
    public async Task EmptyFeed_WritesNothing()
    {
        _readings.Setup(r => r.GetLatestPerMeterAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _feed.Setup(f => f.GetReadingsSinceAsync(It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var result = await Build().IngestNewReadingsAsync();

        Assert.Equal(new IngestionResult(0, 0, 0, Now), result);
        _readings.Verify(r => r.AddRangeAsync(It.IsAny<IReadOnlyCollection<Reading>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
