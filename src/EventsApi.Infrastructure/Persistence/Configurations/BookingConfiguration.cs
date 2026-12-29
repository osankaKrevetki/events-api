using EventsApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsApi.Infrastructure.Persistence.Configurations;

/// <summary>
/// Маппинг брони в таблицу bookings; статус хранится строкой, колонки — в snake_case.
/// </summary>
internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(b => b.EventId)
            .HasColumnName("event_id");

        builder.Property(b => b.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(b => b.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(b => b.ProcessedAt)
            .HasColumnName("processed_at");

        // Каскад: брони удаляются вместе с мероприятием (FK ON DELETE CASCADE).
        // Проверка существования события в фоновом сервисе остаётся защитой от гонок
        // (событие может быть удалено в момент обработки брони).
        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .HasConstraintName("fk_bookings_event_id_events_id");
    }
}
