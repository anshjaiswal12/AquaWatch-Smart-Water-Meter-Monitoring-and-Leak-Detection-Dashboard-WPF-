using AquaWatch.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaWatch.Data.Persistence.Configurations;

/// <summary>Fluent mapping for <see cref="Alert"/>. Deleting a meter cascades to its alerts.</summary>
public sealed class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("Alerts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(64);
        builder.Property(a => a.Severity).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.Message).IsRequired().HasMaxLength(500);
        builder.Property(a => a.DetectedAtUtc).IsRequired();

        builder.HasOne<Meter>()
            .WithMany()
            .HasForeignKey(a => a.MeterId)
            .OnDelete(DeleteBehavior.Cascade);

        // Supports the duplicate-suppression lookup (same meter and type, unacknowledged, recent).
        builder.HasIndex(a => new { a.MeterId, a.Type, a.IsAcknowledged, a.DetectedAtUtc });
    }
}
