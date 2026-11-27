using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RegistrationCode",
                table: "events",
                type: "character(32)",
                fixedLength: true,
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "RegistrationsEnabled",
                table: "events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Eventos já cadastrados também ganham link: código aleatório por evento, com inscrições liberadas
            // (eventos com data passada não aceitam inscrições pela regra do domínio).
            migrationBuilder.Sql("""
                UPDATE "events" SET "RegistrationCode" = replace(gen_random_uuid()::text, '-', ''), "RegistrationsEnabled" = TRUE;
                ALTER TABLE "events" ALTER COLUMN "RegistrationCode" DROP DEFAULT;
                ALTER TABLE "events" ALTER COLUMN "RegistrationsEnabled" DROP DEFAULT;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_events_TenantId_RegistrationCode",
                table: "events",
                columns: new[] { "TenantId", "RegistrationCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_events_TenantId_RegistrationCode",
                table: "events");

            migrationBuilder.DropColumn(
                name: "RegistrationCode",
                table: "events");

            migrationBuilder.DropColumn(
                name: "RegistrationsEnabled",
                table: "events");
        }
    }
}
