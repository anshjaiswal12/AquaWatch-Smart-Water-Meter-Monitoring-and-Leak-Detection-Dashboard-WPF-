using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IAlertRepository"/>.</summary>
public sealed class AlertRepository(IDbContextFactory<AquaWatchDbContext> contextFactory)
    : EfRepository<Alert>(contextFactory), IAlertRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Alert>> GetUnacknowledgedAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Alerts.AsNoTracking()
            .Where(a => !a.IsAcknowledged)
            .OrderByDescending(a => a.DetectedAtUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Alert>> GetFilteredAsync(AlertFilter filter, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await ApplyFilter(db, filter).AsNoTracking()
            .OrderByDescending(a => a.DetectedAtUtc)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsUnacknowledgedSinceAsync(int meterId, AlertType type, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Alerts.AnyAsync(
            a => a.MeterId == meterId && a.Type == type && !a.IsAcknowledged && a.DetectedAtUtc >= sinceUtc,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> AcknowledgeAsync(int alertId, DateTime atUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Alerts
            .Where(a => a.Id == alertId && !a.IsAcknowledged)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.IsAcknowledged, true)
                .SetProperty(a => a.AcknowledgedAtUtc, atUtc), cancellationToken);
        return updated > 0;
    }

    /// <inheritdoc />
    public async Task<int> AcknowledgeMatchingAsync(AlertFilter filter, DateTime atUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await ApplyFilter(db, filter)
            .Where(a => !a.IsAcknowledged)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.IsAcknowledged, true)
                .SetProperty(a => a.AcknowledgedAtUtc, atUtc), cancellationToken);
    }

    /// <summary>Applies every non-null field of the filter. Shared by reads and bulk updates, so both select the same rows.</summary>
    private static IQueryable<Alert> ApplyFilter(AquaWatchDbContext db, AlertFilter filter)
    {
        var query = db.Alerts.AsQueryable();

        if (filter.Severity is { } severity)
        {
            query = query.Where(a => a.Severity == severity);
        }

        if (filter.Type is { } type)
        {
            query = query.Where(a => a.Type == type);
        }

        if (filter.ZoneId is { } zoneId)
        {
            query = query.Where(a => db.Meters.Any(m => m.Id == a.MeterId && m.ZoneId == zoneId));
        }

        if (filter.FromUtc is { } from)
        {
            query = query.Where(a => a.DetectedAtUtc >= from);
        }

        if (filter.ToUtc is { } to)
        {
            query = query.Where(a => a.DetectedAtUtc < to);
        }

        if (filter.IsAcknowledged is { } acknowledged)
        {
            query = query.Where(a => a.IsAcknowledged == acknowledged);
        }

        return query;
    }
}
