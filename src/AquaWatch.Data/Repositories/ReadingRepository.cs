using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IReadingRepository"/>. Usage totals are computed with GROUP BY in SQL,
/// so only the aggregated rows (one per zone and bucket) leave the database.
/// </summary>
public sealed class ReadingRepository(IDbContextFactory<AquaWatchDbContext> contextFactory)
    : EfRepository<Reading>(contextFactory), IReadingRepository
{
    /// <inheritdoc />
    public async Task AddRangeAsync(IReadOnlyCollection<Reading> readings, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        db.Readings.AddRange(readings);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Reading>> GetByMeterInRangeAsync(int meterId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Readings.AsNoTracking()
            .Where(r => r.MeterId == meterId && r.TimestampUtc >= fromUtc && r.TimestampUtc < toUtc)
            .OrderBy(r => r.TimestampUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Reading>> GetLatestPerMeterAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        // For each meter, pick the id of its newest reading in a correlated subquery. The (MeterId, TimestampUtc) index serves it.
        return await db.Readings.AsNoTracking()
            .Where(r => r.Id == db.Readings
                .Where(x => x.MeterId == r.MeterId)
                .OrderByDescending(x => x.TimestampUtc)
                .ThenByDescending(x => x.Id)
                .Select(x => x.Id)
                .First())
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ZoneUsagePoint>> GetUsageByZoneAsync(DateTime fromUtc, DateTime toUtc, UsageBucket bucket, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var hourly = bucket == UsageBucket.Hour;

        // The GROUP BY and SUM run in SQL. Hour is 0 for day buckets so the same query shape serves both.
        var groups = await (
            from reading in db.Readings.AsNoTracking()
            join meter in db.Meters.AsNoTracking() on reading.MeterId equals meter.Id
            join zone in db.Zones.AsNoTracking() on meter.ZoneId equals zone.Id
            where reading.TimestampUtc >= fromUtc && reading.TimestampUtc < toUtc
            group reading by new
            {
                zone.Id,
                zone.Name,
                reading.TimestampUtc.Year,
                reading.TimestampUtc.Month,
                reading.TimestampUtc.Day,
                Hour = hourly ? reading.TimestampUtc.Hour : 0,
            } into g
            select new
            {
                g.Key.Id,
                g.Key.Name,
                g.Key.Year,
                g.Key.Month,
                g.Key.Day,
                g.Key.Hour,
                Volume = g.Sum(x => x.VolumeLitres),
            }).ToListAsync(cancellationToken);

        return groups
            .Select(g => new ZoneUsagePoint(
                g.Id,
                g.Name,
                new DateTime(g.Year, g.Month, g.Day, g.Hour, 0, 0, DateTimeKind.Utc),
                g.Volume))
            .OrderBy(p => p.BucketStartUtc)
            .ThenBy(p => p.ZoneName)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<UsageSummaryDto> GetSummaryAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var inRange = db.Readings.AsNoTracking()
            .Where(r => r.TimestampUtc >= fromUtc && r.TimestampUtc < toUtc);

        // Three simple aggregates, each translated to one SQL statement. Nothing is loaded into memory.
        var total = await inRange.SumAsync(r => r.VolumeLitres, cancellationToken);
        var readingCount = await inRange.CountAsync(cancellationToken);
        var meterCount = await inRange.Select(r => r.MeterId).Distinct().CountAsync(cancellationToken);

        return new UsageSummaryDto(fromUtc, toUtc, total, meterCount, readingCount);
    }
}
