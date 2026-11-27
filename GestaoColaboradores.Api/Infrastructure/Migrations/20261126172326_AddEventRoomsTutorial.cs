using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventRoomsTutorial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS: o Down não consegue remover o rótulo, e a migration precisa poder ser reaplicada.
            migrationBuilder.Sql("""ALTER TYPE tutorial ADD VALUE IF NOT EXISTS 'event_rooms';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // O PostgreSQL não remove rótulo de ENUM: 'event_rooms' fica no tipo, sem uso. Saem só os registros desse tutorial.
            migrationBuilder.Sql("""DELETE FROM "user_tutorials" WHERE "Tutorial" = 'event_rooms';""");
        }
    }
}
