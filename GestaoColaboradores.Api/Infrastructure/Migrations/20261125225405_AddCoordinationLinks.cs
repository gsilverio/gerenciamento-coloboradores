using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCoordinationLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS: o Down não consegue remover o rótulo, e a migration precisa poder ser reaplicada.
            migrationBuilder.Sql("""ALTER TYPE collaborator_link_source ADD VALUE IF NOT EXISTS 'coordination';""");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ConsentAcceptedAt",
                table: "tenant_collaborators",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // O PostgreSQL não remove rótulo de ENUM: 'coordination' fica no tipo, sem uso. A versão anterior exige aceite em todo vínculo,
            // então os vínculos feitos pela coordenação, ainda sem aceite, deixam de existir.
            migrationBuilder.Sql("""DELETE FROM "tenant_collaborators" WHERE "ConsentAcceptedAt" IS NULL;""");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ConsentAcceptedAt",
                table: "tenant_collaborators",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }
    }
}
