using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCollaboratorPool : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CollaboratorId",
                table: "event_staff_members",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "collaborators",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    NormalizedName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Cpf = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 11, nullable: false),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                    PreferredRoleId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PostalCode = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 8, nullable: false),
                    Street = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Number = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Complement = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    District = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    City = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    NormalizedCity = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    State = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 2, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ConsentAcceptedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_collaborators", x => x.Id);
                    table.ForeignKey(
                        name: "FK_collaborators_staff_roles_PreferredRoleId",
                        column: x => x.PreferredRoleId,
                        principalTable: "staff_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_CollaboratorId",
                table: "event_staff_members",
                column: "CollaboratorId");

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_Cpf",
                table: "collaborators",
                column: "Cpf",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_NormalizedName",
                table: "collaborators",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_PreferredRoleId",
                table: "collaborators",
                column: "PreferredRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_State_NormalizedCity",
                table: "collaborators",
                columns: new[] { "State", "NormalizedCity" });

            migrationBuilder.AddForeignKey(
                name: "FK_event_staff_members_collaborators_CollaboratorId",
                table: "event_staff_members",
                column: "CollaboratorId",
                principalTable: "collaborators",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_event_staff_members_collaborators_CollaboratorId",
                table: "event_staff_members");

            migrationBuilder.DropTable(
                name: "collaborators");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_CollaboratorId",
                table: "event_staff_members");

            migrationBuilder.DropColumn(
                name: "CollaboratorId",
                table: "event_staff_members");
        }
    }
}
