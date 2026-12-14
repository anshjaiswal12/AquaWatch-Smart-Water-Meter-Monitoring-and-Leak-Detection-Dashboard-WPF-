using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Repositories;

/// <summary>EF Core implementation of <see cref="IZoneRepository"/>.</summary>
public sealed class ZoneRepository(IDbContextFactory<AquaWatchDbContext> contextFactory)
    : EfRepository<Zone>(contextFactory), IZoneRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Zone>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Zones.AsNoTracking().OrderBy(z => z.Name).ToListAsync(cancellationToken);
    }
}
