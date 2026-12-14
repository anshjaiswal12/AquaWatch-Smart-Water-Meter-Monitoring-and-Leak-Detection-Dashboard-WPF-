using AquaWatch.Api.Configuration;
using AquaWatch.Api.Simulation;
using AquaWatch.Core.Contracts;
using Microsoft.Extensions.Options;
using Xunit;

namespace AquaWatch.Tests.Api;

public sealed class InMemoryReadingStoreTests
{
    private static InMemoryReadingStore Store(int retentionMinutes = 60) =>
        new(Microsoft.Extensions.Options.Options.Create(new SimulatorOptions { RetentionMinutes = retentionMinutes }));

    private static readonly DateTime T0 = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Add_ReadingOutsideRetention_IsRemoved()
    {
        var store = Store(retentionMinutes: 60);

        store.Add([new MeterReadingDto("AQ-1001", T0, 1, 0.1)]);
        store.Add([new MeterReadingDto("AQ-1001", T0.AddMinutes(120), 1, 0.1)]);

        var remaining = store.GetSince(DateTime.MinValue);
        var only = Assert.Single(remaining);
        Assert.Equal(T0.AddMinutes(120), only.TimestampUtc);
    }

    [Fact]
    public void GetLatestPerMeter_ReturnsNewestReadingForEachSerial()
    {
        var store = Store();

        store.Add(
        [
            new MeterReadingDto("AQ-1001", T0, 1, 0.1),
            new MeterReadingDto("AQ-1001", T0.AddMinutes(5), 2, 0.2),
            new MeterReadingDto("AQ-1002", T0.AddMinutes(3), 3, 0.3),
        ]);

        var latest = store.GetLatestPerMeter();

        Assert.Equal(2, latest.Count);
        Assert.Equal(2, latest.Single(r => r.SerialNumber == "AQ-1001").VolumeLitres);
        Assert.Equal(3, latest.Single(r => r.SerialNumber == "AQ-1002").VolumeLitres);
    }

    [Fact]
    public void GetSince_ExcludesReadingsBeforeTheCutoff()
    {
        var store = Store();
        store.Add(
        [
            new MeterReadingDto("AQ-1001", T0, 1, 0.1),
            new MeterReadingDto("AQ-1001", T0.AddMinutes(10), 2, 0.2),
        ]);

        var since = store.GetSince(T0.AddMinutes(5));

        var only = Assert.Single(since);
        Assert.Equal(T0.AddMinutes(10), only.TimestampUtc);
    }
}
