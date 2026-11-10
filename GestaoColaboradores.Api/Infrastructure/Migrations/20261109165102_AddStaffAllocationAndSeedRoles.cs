using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffAllocationAndSeedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAllocated",
                table: "event_staff_members",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // Ajuste manual sobre o InsertData gerado: bancos existentes podem já ter funções com o mesmo nome
            // (índice único em NormalizedName). Insere somente as ausentes, preservando os cadastros do usuário.
            // O modelo continua declarando HasData (StaffRoleSeed); os valores abaixo são os mesmos.
            (string Id, string Description, string Name, string NormalizedName)[] roles =
            [
                ("01A1C200-0000-7000-8000-000000000001", null, "Chefe de sala", "CHEFE DE SALA"),
                ("01A1C200-0000-7000-8000-000000000002", null, "Fiscal de sala", "FISCAL DE SALA"),
                ("01A1C200-0000-7000-8000-000000000003", null, "Fiscal de banheiro", "FISCAL DE BANHEIRO"),
                ("01A1C200-0000-7000-8000-000000000004", "Apoio sem sala fixa.", "Volante", "VOLANTE"),
                ("01A1C200-0000-7000-8000-000000000005", "Atendimento especializado.", "Transcritor", "TRANSCRITOR"),
                ("01A1C200-0000-7000-8000-000000000006", "Atendimento especializado.", "Ledor", "LEDOR"),
                ("01A1C200-0000-7000-8000-000000000007", "Atendimento especializado em língua estrangeira.", "Ledor – Espanhol", "LEDOR – ESPANHOL"),
                ("01A1C200-0000-7000-8000-000000000008", "Atendimento especializado em língua estrangeira.", "Ledor – Inglês", "LEDOR – INGLES"),
                ("01A1C200-0000-7000-8000-000000000009", "Atendimento especializado.", "Ledor/Transcritor", "LEDOR/TRANSCRITOR"),
                ("01A1C200-0000-7000-8000-00000000000A", "Atendimento especializado em língua estrangeira.", "Ledor/Transcritor – Espanhol", "LEDOR/TRANSCRITOR – ESPANHOL"),
                ("01A1C200-0000-7000-8000-00000000000B", "Atendimento especializado em língua estrangeira.", "Ledor/Transcritor – Inglês", "LEDOR/TRANSCRITOR – INGLES"),
            ];
            const long seededAt = 1309281878016000000L;
            foreach (var role in roles)
            {
                var description = role.Description is null ? "NULL" : $"'{role.Description}'";
                migrationBuilder.Sql(
                    $"""
                    INSERT INTO "staff_roles" ("Id", "CreatedAt", "Description", "Name", "NormalizedName", "UpdatedAt", "Version")
                    SELECT '{role.Id}', {seededAt}, {description}, '{role.Name}', '{role.NormalizedName}', {seededAt}, '{role.Id}'
                    WHERE NOT EXISTS (SELECT 1 FROM "staff_roles" WHERE "NormalizedName" = '{role.NormalizedName}');
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000001"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000002"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000003"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000007"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000008"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000009"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-00000000000a"));

            migrationBuilder.DeleteData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-00000000000b"));

            migrationBuilder.DropColumn(
                name: "IsAllocated",
                table: "event_staff_members");
        }
    }
}
