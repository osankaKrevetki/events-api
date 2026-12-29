using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventsApi.Infrastructure.Migrations
{
    /// <summary>
    /// Токен конкурентности xmin для мероприятий. Миграция пуста: xmin — системная
    /// колонка PostgreSQL, она существует в каждой таблице, создавать её нельзя.
    /// Миграция нужна только чтобы обновить снапшот модели (иначе EF считает,
    /// что модель расходится с последней миграцией).
    /// </summary>
    public partial class EventXminConcurrencyToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
