using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Domain.Tutorials;
using Npgsql.NameTranslation;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Enums persistidos como tipo <c>ENUM</c> nativo do PostgreSQL, com tipo e rótulos em snake_case
/// (<c>attendance_status</c>: <c>pending</c>, <c>present</c>…). Novos valores exigem migration (<c>ALTER TYPE ... ADD VALUE</c>).
/// </summary>
internal static class PostgresEnums
{
    private static readonly NpgsqlSnakeCaseNameTranslator SnakeCase = new();

    /// <summary>Registra todos os enums do domínio no provedor.</summary>
    internal static void Map(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MapEnum<AttendanceStatus>("attendance_status", nameTranslator: SnakeCase);
        npgsql.MapEnum<TenantRole>("tenant_role", nameTranslator: SnakeCase);
        npgsql.MapEnum<CollaboratorLinkSource>("collaborator_link_source", nameTranslator: SnakeCase);
        npgsql.MapEnum<RoomHistoryAction>("room_history_action", nameTranslator: SnakeCase);
        npgsql.MapEnum<RoomServiceType>("room_service_type", nameTranslator: SnakeCase);
        npgsql.MapEnum<Tutorial>("tutorial", nameTranslator: SnakeCase);
    }

    /// <summary>Converte o nome do membro C# (<c>Present</c>) no rótulo gravado (<c>present</c>).</summary>
    internal static string ToLabel(string memberName) => SnakeCase.TranslateMemberName(memberName);
}
