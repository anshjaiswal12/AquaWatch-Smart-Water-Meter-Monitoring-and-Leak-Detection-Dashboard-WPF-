using AquaWatch.Core.Models;
using AquaWatch.Core.Simulation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaWatch.Data.Persistence.Configurations;

/// <summary>Fluent mapping for <see cref="Zone"/>, including the seed zones from <see cref="SimulatedFleet"/>.</summary>
public sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable("Zones");
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Name).IsRequired().HasMaxLength(80);
        builder.Property(z => z.Description).HasMaxLength(500);
        builder.HasIndex(z => z.Name).IsUnique();

        // Ids are fixed (1-based) so the seed is deterministic and migrations stay stable.
        builder.HasData(
            SimulatedFleet.ZoneNames
                .Select((name, index) => new Zone { Id = index + 1, Name = name, Description = "Simulated service zone" })
                .ToArray());
    }
}
