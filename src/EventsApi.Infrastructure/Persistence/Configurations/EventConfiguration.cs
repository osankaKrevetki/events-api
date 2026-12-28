using EventsApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsApi.Infrastructure.Persistence.Configurations;

/// <summary>
/// Маппинг мероприятия в таблицу events; колонки — в snake_case.
/// </summary>
internal sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("events");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.Title)
            .HasColumnName("title")
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Description)
            .HasColumnName("description")
            .HasMaxLength(2000);

        builder.Property(e => e.StartAt)
            .HasColumnName("start_at");

        builder.Property(e => e.EndAt)
            .HasColumnName("end_at");

        builder.Property(e => e.TotalSeats)
            .HasColumnName("total_seats");

        builder.Property(e => e.AvailableSeats)
            .HasColumnName("available_seats");
        // Связь с бронями настраивается в BookingConfiguration (HasOne/WithMany) — в одном месте.
    }
}
