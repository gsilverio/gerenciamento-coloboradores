using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFavoritesAndEventPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFavorite",
                table: "tenant_collaborators",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SecondRoleId",
                table: "tenant_collaborators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ThirdRoleId",
                table: "tenant_collaborators",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "event_positions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_positions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_positions_events_EventId",
                        column: x => x.EventId,
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_positions_staff_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "staff_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_positions_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_SecondRoleId",
                table: "tenant_collaborators",
                column: "SecondRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_ThirdRoleId",
                table: "tenant_collaborators",
                column: "ThirdRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_event_positions_EventId",
                table: "event_positions",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_event_positions_RoleId",
                table: "event_positions",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_event_positions_TenantId_EventId_RoleId",
                table: "event_positions",
                columns: new[] { "TenantId", "EventId", "RoleId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_tenant_collaborators_staff_roles_SecondRoleId",
                table: "tenant_collaborators",
                column: "SecondRoleId",
                principalTable: "staff_roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_tenant_collaborators_staff_roles_ThirdRoleId",
                table: "tenant_collaborators",
                column: "ThirdRoleId",
                principalTable: "staff_roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tenant_collaborators_staff_roles_SecondRoleId",
                table: "tenant_collaborators");

            migrationBuilder.DropForeignKey(
                name: "FK_tenant_collaborators_staff_roles_ThirdRoleId",
                table: "tenant_collaborators");

            migrationBuilder.DropTable(
                name: "event_positions");

            migrationBuilder.DropIndex(
                name: "IX_tenant_collaborators_SecondRoleId",
                table: "tenant_collaborators");

            migrationBuilder.DropIndex(
                name: "IX_tenant_collaborators_ThirdRoleId",
                table: "tenant_collaborators");

            migrationBuilder.DropColumn(
                name: "IsFavorite",
                table: "tenant_collaborators");

            migrationBuilder.DropColumn(
                name: "SecondRoleId",
                table: "tenant_collaborators");

            migrationBuilder.DropColumn(
                name: "ThirdRoleId",
                table: "tenant_collaborators");
        }
    }
}
