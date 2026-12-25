using EventsApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsApi.DataAccess.Configurations;

/// <summary>
/// Маппинг брони в таблицу bookings; статус хранится строкой.
/// </summary>
internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(b => b.EventId);
        builder.Property(b => b.CreatedAt);
        builder.Property(b => b.ProcessedAt);

        // Каскад: брони удаляются вместе с мероприятием (FK ON DELETE CASCADE).
        // Проверка существования события в фоновом сервисе остаётся защитой от гонок
        // (событие может быть удалено в момент обработки брони).
        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId);
    }
}
