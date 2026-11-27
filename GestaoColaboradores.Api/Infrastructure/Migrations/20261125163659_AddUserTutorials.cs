using System;
using GestaoColaboradores.Api.Domain.Tutorials;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTutorials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .Annotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner");

            migrationBuilder.CreateTable(
                name: "user_tutorials",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tutorial = table.Column<Tutorial>(type: "tutorial", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_tutorials", x => new { x.UserId, x.Tutorial });
                    table.ForeignKey(
                        name: "FK_user_tutorials_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_tutorials");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:tutorial", "collaborators,event_details,events,platform,roles,tenant_members");
        }
    }
}
