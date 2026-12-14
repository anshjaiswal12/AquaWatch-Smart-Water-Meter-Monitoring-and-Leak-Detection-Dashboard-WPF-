using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IMeterRepository"/>. Reads include the zone so views can show its name.</summary>
public sealed class MeterRepository(IDbContextFactory<AquaWatchDbContext> contextFactory)
    : EfRepository<Meter>(contextFactory), IMeterRepository
{
    /// <inheritdoc />
    public override async Task<Meter?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Meters.AsNoTracking().Include(m => m.Zone)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Meter>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Meters.AsNoTracking().Include(m => m.Zone)
            .OrderBy(m => m.SerialNumber).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Meter>> GetByZoneAsync(int zoneId, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Meters.AsNoTracking().Include(m => m.Zone)
            .Where(m => m.ZoneId == zoneId)
            .OrderBy(m => m.SerialNumber).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Meter?> GetBySerialNumberAsync(string serialNumber, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Meters.AsNoTracking().Include(m => m.Zone)
            .FirstOrDefaultAsync(m => m.SerialNumber == serialNumber, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SerialNumberExistsAsync(string serialNumber, int? excludingMeterId, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Meters.AnyAsync(
            m => m.SerialNumber == serialNumber && (excludingMeterId == null || m.Id != excludingMeterId),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> SetStatusAsync(int meterId, MeterStatus status, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Meters.Where(m => m.Id == meterId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.Status, status), cancellationToken);
        return updated > 0;
    }

    /// <inheritdoc />
    public async Task SetLastReadingAsync(int meterId, DateTime atUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        await db.Meters
            .Where(m => m.Id == meterId && (m.LastReadingAt == null || m.LastReadingAt < atUtc))
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.LastReadingAt, atUtc), cancellationToken);
    }
}
