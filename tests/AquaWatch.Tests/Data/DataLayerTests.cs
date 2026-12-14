using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Simulation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AquaWatch.Tests.Data;

public sealed class DataLayerTests : IDisposable
{
    private readonly SqliteDataFixture _db = new();

    [Fact]
    public async Task SeededDatabase_ContainsEveryZoneAndMeterFromTheFleet()
    {
        var zones = await _db.Zones.GetAllAsync();
        var meters = await _db.Meters.GetAllAsync();

        Assert.Equal(SimulatedFleet.ZoneNames.Count, zones.Count);
        Assert.Equal(SimulatedFleet.Meters.Count, meters.Count);
        Assert.All(SimulatedFleet.Meters, seed => Assert.Contains(meters, m => m.SerialNumber == seed.SerialNumber));
    }

    [Fact]
    public async Task AddMeter_DuplicateSerialNumber_ThrowsDbUpdateException()
    {
        var duplicate = new Meter
        {
            SerialNumber = "AQ-1001",
            CustomerName = "Duplicate",
            Address = "1 Nowhere",
            ZoneId = 1,
            InstalledOn = new DateOnly(2026, 1, 1),
        };

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.Meters.AddAsync(duplicate));
    }

    [Fact]
    public async Task DeleteMeter_CascadesToItsReadingsAndAlerts()
    {
        var meter = (await _db.Meters.GetAllAsync()).First();
        var at = new DateTime(2026, 1, 10, 2, 0, 0, DateTimeKind.Utc);
        await _db.Readings.AddRangeAsync([new Reading { MeterId = meter.Id, TimestampUtc = at, VolumeLitres = 1, FlowRateLitresPerMinute = 0.5 }]);
        await _db.Alerts.AddAsync(new Alert
        {
            MeterId = meter.Id,
            Type = AlertType.NightTimeContinuousFlow,
            Severity = AlertSeverity.High,
            Message = "test",
            DetectedAtUtc = at,
        });

        var deleted = await _db.Meters.DeleteAsync(meter.Id);

        Assert.True(deleted);
        Assert.Empty(await _db.Readings.GetByMeterInRangeAsync(meter.Id, at.AddDays(-1), at.AddDays(1)));
        Assert.Empty(await _db.Alerts.GetFilteredAsync(new AlertFilter()));
    }

    [Fact]
    public async Task DeleteZone_WithMeters_IsRestrictedByForeignKey()
    {
        var zone = (await _db.Zones.GetAllAsync()).First();

        await Assert.ThrowsAsync<SqliteException>(() => _db.Zones.DeleteAsync(zone.Id));
    }

    [Fact]
    public async Task GetUsageByZone_HourBucket_SumsVolumePerZoneAndHour()
    {
        var zone1Meters = await _db.Meters.GetByZoneAsync(1);
        var first = zone1Meters[0].Id;
        var second = zone1Meters[1].Id;
        await _db.Readings.AddRangeAsync(
        [
            Reading(first, 2026, 1, 10, 10, 0, 5),
            Reading(second, 2026, 1, 10, 10, 15, 7),
            Reading(first, 2026, 1, 10, 11, 0, 3),
        ]);

        var points = await _db.Readings.GetUsageByZoneAsync(
            new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc),
            UsageBucket.Hour);

        Assert.Equal(2, points.Count);
        Assert.Equal(new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc), points[0].BucketStartUtc);
        Assert.Equal(12, points[0].VolumeLitres, precision: 6);
        Assert.Equal(3, points[1].VolumeLitres, precision: 6);
        Assert.Equal(zone1Meters[0].Zone!.Name, points[0].ZoneName);
    }

    [Fact]
    public async Task GetUsageByZone_DayBucket_SumsWholeDay()
    {
        var meter = (await _db.Meters.GetByZoneAsync(1))[0].Id;
        await _db.Readings.AddRangeAsync(
        [
            Reading(meter, 2026, 1, 10, 10, 0, 5),
            Reading(meter, 2026, 1, 10, 23, 0, 4),
        ]);

        var points = await _db.Readings.GetUsageByZoneAsync(
            new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc),
            UsageBucket.Day);

        var single = Assert.Single(points);
        Assert.Equal(new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), single.BucketStartUtc);
        Assert.Equal(9, single.VolumeLitres, precision: 6);
    }

    [Fact]
    public async Task GetLatestPerMeter_ReturnsOnlyTheNewestReadingForEachMeter()
    {
        var meter = (await _db.Meters.GetByZoneAsync(1))[0].Id;
        await _db.Readings.AddRangeAsync(
        [
            Reading(meter, 2026, 1, 10, 8, 0, 1),
            Reading(meter, 2026, 1, 10, 9, 0, 2),
        ]);

        var latest = await _db.Readings.GetLatestPerMeterAsync();

        var reading = Assert.Single(latest, r => r.MeterId == meter);
        Assert.Equal(new DateTime(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc), reading.TimestampUtc);
    }

    [Fact]
    public async Task GetFilteredAlerts_BySeverity_ReturnsOnlyMatchingAlerts()
    {
        var meter = (await _db.Meters.GetByZoneAsync(1))[0].Id;
        var at = new DateTime(2026, 1, 10, 3, 0, 0, DateTimeKind.Utc);
        await _db.Alerts.AddAsync(new Alert { MeterId = meter, Type = AlertType.UsageSpike, Severity = AlertSeverity.Low, Message = "low", DetectedAtUtc = at });
        await _db.Alerts.AddAsync(new Alert { MeterId = meter, Type = AlertType.UsageSpike, Severity = AlertSeverity.High, Message = "high", DetectedAtUtc = at });

        var high = await _db.Alerts.GetFilteredAsync(new AlertFilter(Severity: AlertSeverity.High));

        var alert = Assert.Single(high);
        Assert.Equal("high", alert.Message);
    }

    private static Reading Reading(int meterId, int year, int month, int day, int hour, int minute, double volume) => new()
    {
        MeterId = meterId,
        TimestampUtc = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc),
        VolumeLitres = volume,
        FlowRateLitresPerMinute = 1.0,
    };

    public void Dispose() => _db.Dispose();
}

public sealed class MeterWriteTests : IDisposable
{
    private readonly SqliteDataFixture _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task UpdateMeter_PersistsStatusChange()
    {
        var meter = await _db.Meters.GetByIdAsync(1);
        Assert.NotNull(meter);

        meter!.Zone = null;
        meter.Status = MeterStatus.UnderMaintenance;
        await _db.Meters.UpdateAsync(meter);

        var reloaded = await _db.Meters.GetByIdAsync(1);
        Assert.Equal(MeterStatus.UnderMaintenance, reloaded!.Status);
    }

    [Fact]
    public async Task UpdateMeter_ToAnotherMetersSerial_ThrowsDbUpdateException()
    {
        var meter = await _db.Meters.GetByIdAsync(2);
        meter!.Zone = null;
        meter.SerialNumber = "AQ-1001";

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.Meters.UpdateAsync(meter));
    }

    [Fact]
    public async Task SerialNumberExists_ExcludesTheMeterBeingEdited()
    {
        Assert.True(await _db.Meters.SerialNumberExistsAsync("AQ-1001", excludingMeterId: null));
        Assert.False(await _db.Meters.SerialNumberExistsAsync("AQ-1001", excludingMeterId: 1));
        Assert.False(await _db.Meters.SerialNumberExistsAsync("AQ-9999", excludingMeterId: null));
    }

    [Fact]
    public async Task AddMeter_ThenFindItBySerial()
    {
        var zone = (await _db.Zones.GetAllAsync()).First();
        await _db.Meters.AddAsync(new Meter
        {
            SerialNumber = "AQ-2000",
            CustomerName = "New Customer",
            Address = "1 Test Street",
            ZoneId = zone.Id,
            InstalledOn = new DateOnly(2026, 2, 1),
        });

        var added = await _db.Meters.GetBySerialNumberAsync("AQ-2000");

        Assert.NotNull(added);
        Assert.Equal(MeterStatus.Active, added!.Status);
        Assert.True(added.Id > 0);
    }
}

public sealed class Step8DataTests : IDisposable
{
    private readonly SqliteDataFixture _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task SetStatus_UpdatesOnlyTheStatusColumn()
    {
        var before = await _db.Meters.GetByIdAsync(1);
        var updated = await _db.Meters.SetStatusAsync(1, MeterStatus.Faulty);

        var after = await _db.Meters.GetByIdAsync(1);
        Assert.True(updated);
        Assert.Equal(MeterStatus.Faulty, after!.Status);
        Assert.Equal(before!.SerialNumber, after.SerialNumber);
        Assert.Equal(before.CustomerName, after.CustomerName);
    }

    [Fact]
    public async Task SetStatus_UnknownMeter_ReturnsFalse() =>
        Assert.False(await _db.Meters.SetStatusAsync(999_999, MeterStatus.Faulty));

    [Fact]
    public async Task SetLastReading_NeverMovesBackwards()
    {
        var newer = new DateTime(2026, 1, 11, 2, 0, 0, DateTimeKind.Utc);
        var older = new DateTime(2026, 1, 11, 1, 0, 0, DateTimeKind.Utc);

        await _db.Meters.SetLastReadingAsync(1, newer);
        await _db.Meters.SetLastReadingAsync(1, older);

        Assert.Equal(newer, (await _db.Meters.GetByIdAsync(1))!.LastReadingAt);
    }

    [Fact]
    public async Task Summary_SumsVolumeAndCountsMetersAndReadings()
    {
        var from = new DateTime(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddHours(1);
        await _db.Readings.AddRangeAsync(
        [
            new Reading { MeterId = 1, TimestampUtc = from, VolumeLitres = 10, FlowRateLitresPerMinute = 1 },
            new Reading { MeterId = 1, TimestampUtc = from.AddMinutes(5), VolumeLitres = 5, FlowRateLitresPerMinute = 1 },
            new Reading { MeterId = 2, TimestampUtc = from.AddMinutes(10), VolumeLitres = 7, FlowRateLitresPerMinute = 1 },
            new Reading { MeterId = 3, TimestampUtc = to, VolumeLitres = 100, FlowRateLitresPerMinute = 1 },
        ]);

        var summary = await _db.Readings.GetSummaryAsync(from, to);

        Assert.Equal(22, summary.TotalVolumeLitres, precision: 6);
        Assert.Equal(2, summary.MeterCount);
        Assert.Equal(3, summary.ReadingCount);
    }

    [Fact]
    public async Task Summary_EmptyRange_IsZero()
    {
        var from = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var summary = await _db.Readings.GetSummaryAsync(from, from.AddDays(1));

        Assert.Equal(0, summary.TotalVolumeLitres);
        Assert.Equal(0, summary.MeterCount);
        Assert.Equal(0, summary.ReadingCount);
    }
}

public sealed class AlertWriteTests : IDisposable
{
    private static readonly DateTime At = new(2026, 1, 11, 2, 0, 0, DateTimeKind.Utc);

    private readonly SqliteDataFixture _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<int> AddAlertAsync(AlertSeverity severity, AlertType type = AlertType.UsageSpike, int meterId = 1)
    {
        var alert = await _db.Alerts.AddAsync(new Alert
        {
            MeterId = meterId,
            Type = type,
            Severity = severity,
            Message = "test",
            DetectedAtUtc = At,
        });
        return alert.Id;
    }

    [Fact]
    public async Task AcknowledgeOne_SetsTheFlagAndTimestamp_ThenRefusesToRepeat()
    {
        var id = await AddAlertAsync(AlertSeverity.High);

        var first = await _db.Alerts.AcknowledgeAsync(id, At.AddMinutes(5));
        var second = await _db.Alerts.AcknowledgeAsync(id, At.AddMinutes(9));

        Assert.True(first);
        Assert.False(second);
        var stored = (await _db.Alerts.GetFilteredAsync(new AlertFilter())).Single(a => a.Id == id);
        Assert.True(stored.IsAcknowledged);
        Assert.Equal(At.AddMinutes(5), stored.AcknowledgedAtUtc);
    }

    [Fact]
    public async Task AcknowledgeMatching_OnlyTouchesRowsThatMatchTheFilter()
    {
        await AddAlertAsync(AlertSeverity.Critical);
        await AddAlertAsync(AlertSeverity.Critical);
        await AddAlertAsync(AlertSeverity.Low);

        var changed = await _db.Alerts.AcknowledgeMatchingAsync(new AlertFilter(Severity: AlertSeverity.Critical), At);

        Assert.Equal(2, changed);
        Assert.Single(await _db.Alerts.GetUnacknowledgedAsync());
    }

    [Fact]
    public async Task AcknowledgeMatching_ByZone_UsesTheMetersZone()
    {
        // Meter 1 is in zone 1 (seeded). Create one alert on meter 1 and one on a meter in another zone.
        var meters = await _db.Meters.GetAllAsync();
        var otherZoneMeter = meters.First(m => m.ZoneId != meters.First().ZoneId);
        await AddAlertAsync(AlertSeverity.High, meterId: meters.First().Id);
        await AddAlertAsync(AlertSeverity.High, meterId: otherZoneMeter.Id);

        var changed = await _db.Alerts.AcknowledgeMatchingAsync(new AlertFilter(ZoneId: meters.First().ZoneId), At);

        Assert.Equal(1, changed);
        Assert.Single(await _db.Alerts.GetUnacknowledgedAsync());
    }

    [Fact]
    public async Task FilterByState_ReturnsOpenOrAcknowledgedAlerts()
    {
        var open = await AddAlertAsync(AlertSeverity.Medium);
        var done = await AddAlertAsync(AlertSeverity.Medium);
        await _db.Alerts.AcknowledgeAsync(done, At);

        var openOnes = await _db.Alerts.GetFilteredAsync(new AlertFilter(IsAcknowledged: false));
        var doneOnes = await _db.Alerts.GetFilteredAsync(new AlertFilter(IsAcknowledged: true));

        Assert.Equal([open], openOnes.Select(a => a.Id).ToArray());
        Assert.Equal([done], doneOnes.Select(a => a.Id).ToArray());
    }
}
