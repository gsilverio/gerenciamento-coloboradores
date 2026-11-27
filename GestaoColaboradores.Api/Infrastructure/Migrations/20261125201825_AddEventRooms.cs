using System;
using GestaoColaboradores.Api.Domain.Events;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .Annotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .Annotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members");

            migrationBuilder.CreateTable(
                name: "event_rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NormalizedNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Participants = table.Column<int>(type: "integer", nullable: true),
                    Block = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Floor = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ServiceType = table.Column<RoomServiceType>(type: "room_service_type", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_rooms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_rooms_events_EventId",
                        column: x => x.EventId,
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_rooms_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "event_room_positions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_room_positions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_room_positions_event_rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "event_rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_event_room_positions_staff_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "staff_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_room_positions_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_event_room_positions_RoleId",
                table: "event_room_positions",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_event_room_positions_RoomId",
                table: "event_room_positions",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_event_room_positions_TenantId_RoomId_RoleId",
                table: "event_room_positions",
                columns: new[] { "TenantId", "RoomId", "RoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_event_rooms_EventId",
                table: "event_rooms",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_event_rooms_TenantId_EventId_NormalizedNumber",
                table: "event_rooms",
                columns: new[] { "TenantId", "EventId", "NormalizedNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_room_positions");

            migrationBuilder.DropTable(
                name: "event_rooms");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .Annotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .OldAnnotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members");
        }
    }
}
