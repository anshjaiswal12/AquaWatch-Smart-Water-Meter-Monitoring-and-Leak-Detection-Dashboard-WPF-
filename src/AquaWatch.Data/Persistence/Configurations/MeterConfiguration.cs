using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Simulation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaWatch.Data.Persistence.Configurations;

/// <summary>Fluent mapping for <see cref="Meter"/>. Deleting a zone that still has meters is restricted.</summary>
public sealed class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.ToTable("Meters");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.SerialNumber).IsRequired().HasMaxLength(32);
        builder.HasIndex(m => m.SerialNumber).IsUnique();
        builder.Property(m => m.CustomerName).IsRequired().HasMaxLength(120);
        builder.Property(m => m.Address).IsRequired().HasMaxLength(250);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(32);

        builder.HasOne(m => m.Zone)
            .WithMany()
            .HasForeignKey(m => m.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        var zoneIds = SimulatedFleet.ZoneNames
            .Select((name, index) => (name, id: index + 1))
            .ToDictionary(pair => pair.name, pair => pair.id);

        builder.HasData(
            SimulatedFleet.Meters
                .Select((seed, index) => new Meter
                {
                    Id = index + 1,
                    SerialNumber = seed.SerialNumber,
                    CustomerName = seed.CustomerName,
                    Address = seed.Address,
                    ZoneId = zoneIds[seed.ZoneName],
                    Status = MeterStatus.Active,
                    InstalledOn = seed.InstalledOn,
                })
                .ToArray());
    }
}
