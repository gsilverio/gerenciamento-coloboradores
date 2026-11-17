using System;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoColaboradores.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .Annotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .Annotation("Npgsql:Enum:tenant_role", "admin,member,owner")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present");

            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenants", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "tenants",
                columns: new[] { "Id", "CreatedAt", "IsActive", "Name", "Slug", "UpdatedAt", "Version" },
                values: new object[] { new Guid("019a8f00-0000-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "Coordenação Yuri", "coordenacao-yuri", new DateTimeOffset(new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019a8f00-0000-7000-8000-000000000001") });

            migrationBuilder.AddColumn<bool>(
                name: "IsPlatformAdmin",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "staff_roles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "events",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "event_staff_members",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerTenantId",
                table: "collaborators",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.CreateTable(
                name: "tenant_collaborators",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CollaboratorId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreferredRoleId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConsentAcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<CollaboratorLinkSource>(type: "collaborator_link_source", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_collaborators", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_collaborators_collaborators_CollaboratorId",
                        column: x => x.CollaboratorId,
                        principalTable: "collaborators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_collaborators_staff_roles_PreferredRoleId",
                        column: x => x.PreferredRoleId,
                        principalTable: "staff_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_tenant_collaborators_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenant_memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<TenantRole>(type: "tenant_role", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tenant_memberships_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tenant_memberships_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Dados anteriores ao multi-tenant pertencem ao tenant padrão: as colunas novas nasceram com ele como
            // valor padrão, que agora é removido (o código sempre informa o tenant).
            migrationBuilder.Sql("""
                ALTER TABLE "staff_roles" ALTER COLUMN "TenantId" DROP DEFAULT;
                ALTER TABLE "events" ALTER COLUMN "TenantId" DROP DEFAULT;
                ALTER TABLE "event_staff_members" ALTER COLUMN "TenantId" DROP DEFAULT;
                ALTER TABLE "collaborators" ALTER COLUMN "OwnerTenantId" DROP DEFAULT;
                """);

            // Cada pessoa da base ganha o vínculo com o tenant padrão, levando a função de interesse e o aceite
            // (que saem da tabela global logo abaixo). IDs em UUID v7 gerados no banco.
            migrationBuilder.Sql("""
                INSERT INTO "tenant_collaborators" ("Id", "TenantId", "CollaboratorId", "PreferredRoleId", "ConsentAcceptedAt", "Source", "Version", "CreatedAt", "UpdatedAt")
                SELECT encode(set_bit(set_bit(overlay(uuid_send(gen_random_uuid()) placing substring(int8send(floor(extract(epoch from clock_timestamp()) * 1000)::bigint) from 3) from 1 for 6), 52, 1), 53, 1), 'hex')::uuid, '019a8f00-0000-7000-8000-000000000001', c."Id", c."PreferredRoleId", c."ConsentAcceptedAt", 'migration'::collaborator_link_source,
                       encode(set_bit(set_bit(overlay(uuid_send(gen_random_uuid()) placing substring(int8send(floor(extract(epoch from clock_timestamp()) * 1000)::bigint) from 3) from 1 for 6), 52, 1), 53, 1), 'hex')::uuid, c."CreatedAt", c."UpdatedAt"
                FROM "collaborators" c;
                """);

            // Usuários existentes tinham acesso total: viram Owner do tenant padrão.
            migrationBuilder.Sql("""
                INSERT INTO "tenant_memberships" ("Id", "TenantId", "UserId", "Role", "IsActive", "Version", "CreatedAt", "UpdatedAt")
                SELECT encode(set_bit(set_bit(overlay(uuid_send(gen_random_uuid()) placing substring(int8send(floor(extract(epoch from clock_timestamp()) * 1000)::bigint) from 3) from 1 for 6), 52, 1), 53, 1), 'hex')::uuid, '019a8f00-0000-7000-8000-000000000001', u."Id", 'owner'::tenant_role, TRUE, encode(set_bit(set_bit(overlay(uuid_send(gen_random_uuid()) placing substring(int8send(floor(extract(epoch from clock_timestamp()) * 1000)::bigint) from 3) from 1 for 6), 52, 1), 53, 1), 'hex')::uuid, u."CreatedAt", u."CreatedAt"
                FROM "users" u;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_collaborators_staff_roles_PreferredRoleId",
                table: "collaborators");

            migrationBuilder.DropIndex(
                name: "IX_collaborators_PreferredRoleId",
                table: "collaborators");

            migrationBuilder.DropColumn(
                name: "ConsentAcceptedAt",
                table: "collaborators");

            migrationBuilder.DropColumn(
                name: "PreferredRoleId",
                table: "collaborators");

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000001"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000002"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000003"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000004"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000005"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000006"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000007"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000008"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-000000000009"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-00000000000a"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.UpdateData(
                table: "staff_roles",
                keyColumn: "Id",
                keyValue: new Guid("01a1c200-0000-7000-8000-00000000000b"),
                column: "TenantId",
                value: new Guid("019a8f00-0000-7000-8000-000000000001"));

            migrationBuilder.DropIndex(
                name: "IX_staff_roles_NormalizedName",
                table: "staff_roles");

            migrationBuilder.DropIndex(
                name: "IX_events_Date",
                table: "events");

            migrationBuilder.DropIndex(
                name: "IX_events_NormalizedName",
                table: "events");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_EventId_Cpf",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_EventId_NormalizedName",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_EventId_NormalizedRoom",
                table: "event_staff_members");

            migrationBuilder.CreateIndex(
                name: "IX_staff_roles_TenantId_NormalizedName",
                table: "staff_roles",
                columns: new[] { "TenantId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_events_TenantId_Date",
                table: "events",
                columns: new[] { "TenantId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_events_TenantId_NormalizedName",
                table: "events",
                columns: new[] { "TenantId", "NormalizedName" });

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_EventId",
                table: "event_staff_members",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_TenantId_EventId_Cpf",
                table: "event_staff_members",
                columns: new[] { "TenantId", "EventId", "Cpf" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_TenantId_EventId_NormalizedName",
                table: "event_staff_members",
                columns: new[] { "TenantId", "EventId", "NormalizedName" });

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_TenantId_EventId_NormalizedRoom",
                table: "event_staff_members",
                columns: new[] { "TenantId", "EventId", "NormalizedRoom" });

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_OwnerTenantId",
                table: "collaborators",
                column: "OwnerTenantId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_CollaboratorId",
                table: "tenant_collaborators",
                column: "CollaboratorId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_PreferredRoleId",
                table: "tenant_collaborators",
                column: "PreferredRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_TenantId_CollaboratorId",
                table: "tenant_collaborators",
                columns: new[] { "TenantId", "CollaboratorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_collaborators_TenantId_PreferredRoleId",
                table: "tenant_collaborators",
                columns: new[] { "TenantId", "PreferredRoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_memberships_TenantId_UserId",
                table: "tenant_memberships",
                columns: new[] { "TenantId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_memberships_UserId",
                table: "tenant_memberships",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_tenants_Slug",
                table: "tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_collaborators_tenants_OwnerTenantId",
                table: "collaborators",
                column: "OwnerTenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_event_staff_members_tenants_TenantId",
                table: "event_staff_members",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_events_tenants_TenantId",
                table: "events",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_staff_roles_tenants_TenantId",
                table: "staff_roles",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_collaborators_tenants_OwnerTenantId",
                table: "collaborators");

            migrationBuilder.DropForeignKey(
                name: "FK_event_staff_members_tenants_TenantId",
                table: "event_staff_members");

            migrationBuilder.DropForeignKey(
                name: "FK_events_tenants_TenantId",
                table: "events");

            migrationBuilder.DropForeignKey(
                name: "FK_staff_roles_tenants_TenantId",
                table: "staff_roles");

            migrationBuilder.DropTable(
                name: "tenant_collaborators");

            migrationBuilder.DropTable(
                name: "tenant_memberships");

            migrationBuilder.DropTable(
                name: "tenants");

            migrationBuilder.DropIndex(
                name: "IX_staff_roles_TenantId_NormalizedName",
                table: "staff_roles");

            migrationBuilder.DropIndex(
                name: "IX_events_TenantId_Date",
                table: "events");

            migrationBuilder.DropIndex(
                name: "IX_events_TenantId_NormalizedName",
                table: "events");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_EventId",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_TenantId_EventId_Cpf",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_TenantId_EventId_NormalizedName",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_event_staff_members_TenantId_EventId_NormalizedRoom",
                table: "event_staff_members");

            migrationBuilder.DropIndex(
                name: "IX_collaborators_OwnerTenantId",
                table: "collaborators");

            migrationBuilder.DropColumn(
                name: "IsPlatformAdmin",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "staff_roles");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "events");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "event_staff_members");

            migrationBuilder.DropColumn(
                name: "OwnerTenantId",
                table: "collaborators");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:attendance_status", "absent,pending,present")
                .OldAnnotation("Npgsql:Enum:collaborator_link_source", "migration,sign_up")
                .OldAnnotation("Npgsql:Enum:tenant_role", "admin,member,owner");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConsentAcceptedAt",
                table: "collaborators",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "PreferredRoleId",
                table: "collaborators",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_staff_roles_NormalizedName",
                table: "staff_roles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_events_Date",
                table: "events",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_events_NormalizedName",
                table: "events",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_EventId_Cpf",
                table: "event_staff_members",
                columns: new[] { "EventId", "Cpf" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_EventId_NormalizedName",
                table: "event_staff_members",
                columns: new[] { "EventId", "NormalizedName" });

            migrationBuilder.CreateIndex(
                name: "IX_event_staff_members_EventId_NormalizedRoom",
                table: "event_staff_members",
                columns: new[] { "EventId", "NormalizedRoom" });

            migrationBuilder.CreateIndex(
                name: "IX_collaborators_PreferredRoleId",
                table: "collaborators",
                column: "PreferredRoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_collaborators_staff_roles_PreferredRoleId",
                table: "collaborators",
                column: "PreferredRoleId",
                principalTable: "staff_roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
