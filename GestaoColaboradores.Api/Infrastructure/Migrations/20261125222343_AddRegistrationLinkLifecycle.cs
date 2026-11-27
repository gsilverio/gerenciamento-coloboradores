using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationLinkLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_events_TenantId_RegistrationCode",
                table: "events");

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationCode",
                table: "events",
                type: "character(32)",
                fixedLength: true,
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character(32)",
                oldFixedLength: true,
                oldMaxLength: 32);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RegistrationExpiresAt",
                table: "events",
                type: "timestamp with time zone",
                nullable: true);

            // Links já divulgados continuam valendo por mais uma semana.
            migrationBuilder.Sql("""UPDATE "events" SET "RegistrationExpiresAt" = now() + interval '7 days';""");

            migrationBuilder.CreateIndex(
                name: "IX_events_RegistrationCode",
                table: "events",
                column: "RegistrationCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_events_RegistrationCode",
                table: "events");

            migrationBuilder.DropColumn(
                name: "RegistrationExpiresAt",
                table: "events");

            // A versão anterior exige código em todo evento.
            migrationBuilder.Sql("""UPDATE "events" SET "RegistrationCode" = replace(gen_random_uuid()::text, '-', '') WHERE "RegistrationCode" IS NULL;""");

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationCode",
                table: "events",
                type: "character(32)",
                fixedLength: true,
                maxLength: 32,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character(32)",
                oldFixedLength: true,
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_events_TenantId_RegistrationCode",
                table: "events",
                columns: new[] { "TenantId", "RegistrationCode" },
                unique: true);
        }
    }
}
