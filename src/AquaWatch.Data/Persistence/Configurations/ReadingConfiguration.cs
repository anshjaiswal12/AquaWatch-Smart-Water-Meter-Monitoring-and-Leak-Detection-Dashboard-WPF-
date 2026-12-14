using AquaWatch.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaWatch.Data.Persistence.Configurations;

/// <summary>Fluent mapping for <see cref="Reading"/>. Deleting a meter cascades to its readings.</summary>
public sealed class ReadingConfiguration : IEntityTypeConfiguration<Reading>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Reading> builder)
    {
        builder.ToTable("Readings");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.TimestampUtc).IsRequired();

        builder.HasOne<Meter>()
            .WithMany()
            .HasForeignKey(r => r.MeterId)
            .OnDelete(DeleteBehavior.Cascade);

        // Composite index serves "readings of one meter in a time range", the most frequent query.
        builder.HasIndex(r => new { r.MeterId, r.TimestampUtc });
    }
}
