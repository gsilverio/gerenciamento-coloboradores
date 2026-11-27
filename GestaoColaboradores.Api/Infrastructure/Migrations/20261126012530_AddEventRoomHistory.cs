using System;
using GestaoColaboradores.Api.Domain.Events;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventRoomHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "coordination,migration,sign_up")
                .Annotation("Npgsql:Enum:room_history_action", "position_added,position_changed,position_removed,room_changed,room_created,room_deleted,staff_changed,staff_entered,staff_left")
                .Annotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .Annotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "coordination,migration,sign_up")
                .OldAnnotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members");

            migrationBuilder.CreateTable(
                name: "event_room_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Action = table.Column<RoomHistoryAction>(type: "room_history_action", nullable: false),
                    Field = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OldValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NewValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StaffMemberId = table.Column<Guid>(type: "uuid", nullable: true),
                    StaffName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StaffCpf = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_room_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_room_history_events_EventId",
                        column: x => x.EventId,
                        principalTable: "events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_event_room_history_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_event_room_history_EventId",
                table: "event_room_history",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_event_room_history_TenantId_RoomId_OccurredAt",
                table: "event_room_history",
                columns: new[] { "TenantId", "RoomId", "OccurredAt" });

            // Salas que já existiam ganham o registro da criação, com a data delas (IDs em UUID v7 gerados no banco).
            migrationBuilder.Sql("""
                INSERT INTO "event_room_history" ("Id", "TenantId", "EventId", "RoomId", "RoomNumber", "OccurredAt", "ActorName", "Action")
                SELECT encode(set_bit(set_bit(overlay(uuid_send(gen_random_uuid()) placing substring(int8send(floor(extract(epoch from r."CreatedAt") * 1000)::bigint) from 3) from 1 for 6), 52, 1), 53, 1), 'hex')::uuid,
                       r."TenantId", r."EventId", r."Id", r."Number", r."CreatedAt", 'Sistema', 'room_created'::room_history_action
                FROM "event_rooms" r;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "event_room_history");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "coordination,migration,sign_up")
                .Annotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .Annotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "coordination,migration,sign_up")
                .OldAnnotation("Npgsql:Enum:room_history_action", "position_added,position_changed,position_removed,room_changed,room_created,room_deleted,staff_changed,staff_entered,staff_left")
                .OldAnnotation("Npgsql:Enum:room_service_type", "regular,specialized")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members");
        }
    }
}
