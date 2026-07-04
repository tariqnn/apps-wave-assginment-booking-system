using BookingManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BookingManagement.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    // SQL Server's datetime2 has no timezone concept, so EF materializes every DateTime
    // as Kind=Unspecified. Without this, System.Text.Json serializes it with no "Z" suffix
    // and API clients would misread UTC timestamps as local time.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        toProvider => toProvider,
        fromProvider => DateTime.SpecifyKind(fromProvider, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtcConverter = new(
        toProvider => toProvider,
        fromProvider => fromProvider.HasValue ? DateTime.SpecifyKind(fromProvider.Value, DateTimeKind.Utc) : fromProvider);

    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.ResourceId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.UserId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.StartUtc).HasConversion(UtcConverter).IsRequired();
        builder.Property(b => b.EndUtc).HasConversion(UtcConverter).IsRequired();

        builder.Property(b => b.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(b => b.CreatedAtUtc).HasConversion(UtcConverter).IsRequired();
        builder.Property(b => b.CancelledAtUtc).HasConversion(NullableUtcConverter);

        builder.Property(b => b.RowVersion).IsRowVersion();

        // Every read path filters by ResourceId and then by the time window,
        // so this is the index the overlap check and retrieval queries lean on.
        builder.HasIndex(b => new { b.ResourceId, b.StartUtc, b.EndUtc });
    }
}
