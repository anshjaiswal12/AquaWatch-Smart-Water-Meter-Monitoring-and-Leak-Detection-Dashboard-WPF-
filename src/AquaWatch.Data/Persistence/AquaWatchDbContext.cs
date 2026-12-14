using AquaWatch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Persistence;

/// <summary>
/// EF Core context for AquaWatch. The database provider (SQL Server) is chosen by the caller, so the same model runs on SQLite in tests.
/// Entity mapping lives in the IEntityTypeConfiguration classes in the Configurations folder (Fluent API).
/// </summary>
public sealed class AquaWatchDbContext(DbContextOptions<AquaWatchDbContext> options) : DbContext(options)
{
    /// <summary>Zones table.</summary>
    public DbSet<Zone> Zones => Set<Zone>();

    /// <summary>Meters table.</summary>
    public DbSet<Meter> Meters => Set<Meter>();

    /// <summary>Readings table.</summary>
    public DbSet<Reading> Readings => Set<Reading>();

    /// <summary>Alerts table.</summary>
    public DbSet<Alert> Alerts => Set<Alert>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AquaWatchDbContext).Assembly);
    }
}
