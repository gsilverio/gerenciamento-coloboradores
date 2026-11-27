using System.Globalization;
using System.Security.Claims;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Grava o histórico das salas a partir do que muda em cada gravação, na mesma transação. Ficar na gravação (e não em cada handler)
/// garante que nenhum caminho fique de fora: tela, link público, renumeração, exclusões. Registra só o que acontece depois que a sala
/// existe, a partir do registro da criação (as vagas iniciais fazem parte dela).
/// </summary>
internal sealed class RoomHistoryRecorder(IHttpContextAccessor httpContextAccessor, TimeProvider clock) : SaveChangesInterceptor
{
    private const string PublicLinkActor = "Link de inscrição";
    private const string SystemActor = "Sistema";

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is AppDbContext dbContext)
            await RecordAsync(dbContext, cancellationToken);
        return result;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is AppDbContext dbContext)
            RecordAsync(dbContext, CancellationToken.None).GetAwaiter().GetResult();
        return result;
    }

    private async Task RecordAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var tracker = dbContext.ChangeTracker;
        tracker.DetectChanges();
        var rooms = tracker.Entries<EventRoom>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        var positions = tracker.Entries<EventRoomPosition>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        var staff = tracker.Entries<EventStaffMember>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        if (rooms.Count == 0 && positions.Count == 0 && staff.Count == 0)
            return;

        // Evento sendo excluído leva o histórico junto (só eventos vazios são excluídos).
        var deletedEvents = tracker.Entries<Event>().Where(e => e.State == EntityState.Deleted).Select(e => e.Entity.Id).ToHashSet();
        var context = new Context(dbContext, await ActorAsync(dbContext, cancellationToken), clock.GetUtcNow());
        await context.LoadAsync(rooms, staff, cancellationToken);

        foreach (var entry in rooms.Where(e => !deletedEvents.Contains(e.Entity.EventId)))
            RecordRoom(context, entry);
        foreach (var entry in positions)
            RecordPosition(context, entry, deletedEvents);
        foreach (var entry in staff.Where(e => !deletedEvents.Contains(e.Entity.EventId)))
            RecordStaff(context, entry);

        dbContext.EventRoomHistory.AddRange(context.Entries);
    }

    private static void RecordRoom(Context context, EntityEntry<EventRoom> entry)
    {
        var room = entry.Entity;
        if (entry.State == EntityState.Added)
        {
            context.Add(room.TenantId, room.EventId, room.Id, room.Number, RoomHistoryAction.RoomCreated);
            return;
        }

        var original = entry.OriginalValues;
        if (entry.State == EntityState.Deleted)
        {
            context.Add(room.TenantId, room.EventId, room.Id, original.GetValue<string>(nameof(EventRoom.Number)), RoomHistoryAction.RoomDeleted);
            return;
        }

        foreach (var field in new[] { nameof(EventRoom.Number), nameof(EventRoom.Participants), nameof(EventRoom.Block), nameof(EventRoom.Floor),
                     nameof(EventRoom.ServiceType), nameof(EventRoom.Notes) })
        {
            var before = Text(original[field]);
            var after = Text(entry.CurrentValues[field]);
            if (before != after)
                context.Add(room.TenantId, room.EventId, room.Id, room.Number, RoomHistoryAction.RoomChanged, field, before, after);
        }
    }

    private static void RecordPosition(Context context, EntityEntry<EventRoomPosition> entry, HashSet<Guid> deletedEvents)
    {
        var position = entry.Entity;
        var room = context.Room(position.RoomId);
        // Vagas criadas junto com a sala, ou que saem com ela, não são registradas à parte.
        if (room is null || room.State is EntityState.Added or EntityState.Deleted || deletedEvents.Contains(room.EventId))
            return;

        var role = context.RoleName(position.RoleId);
        var (action, before, after) = entry.State switch
        {
            EntityState.Added => (RoomHistoryAction.PositionAdded, null, position.Quantity.ToString(CultureInfo.InvariantCulture)),
            EntityState.Deleted => (RoomHistoryAction.PositionRemoved, entry.OriginalValues.GetValue<int>(nameof(EventRoomPosition.Quantity)).ToString(CultureInfo.InvariantCulture), null),
            _ => (RoomHistoryAction.PositionChanged, entry.OriginalValues.GetValue<int>(nameof(EventRoomPosition.Quantity)).ToString(CultureInfo.InvariantCulture),
                position.Quantity.ToString(CultureInfo.InvariantCulture)),
        };
        if (action == RoomHistoryAction.PositionChanged && before == after)
            return;
        context.Add(position.TenantId, room.EventId, room.Id, room.Number, action, role, before, after);
    }

    private static void RecordStaff(Context context, EntityEntry<EventStaffMember> entry)
    {
        var member = entry.Entity;
        var original = entry.OriginalValues;
        var wasIn = entry.State == EntityState.Added ? null : context.RoomOf(member.EventId, original.GetValue<string?>(nameof(EventStaffMember.NormalizedRoom)));
        var isIn = entry.State == EntityState.Deleted ? null : context.RoomOf(member.EventId, member.NormalizedRoom);
        var beforeName = entry.State == EntityState.Added ? member.FullName : original.GetValue<string>(nameof(EventStaffMember.FullName));
        var beforeCpf = entry.State == EntityState.Added ? member.Cpf : original.GetValue<Cpf>(nameof(EventStaffMember.Cpf));
        var beforeRole = entry.State == EntityState.Added ? null : context.RoleName(original.GetValue<Guid?>(nameof(EventStaffMember.RoleId)));

        if (wasIn?.Id != isIn?.Id)
        {
            if (wasIn is not null)
                context.Add(member.TenantId, member.EventId, wasIn.Id, wasIn.Number, RoomHistoryAction.StaffLeft, "Role", beforeRole, null, member.Id, beforeName, beforeCpf);
            if (isIn is not null)
                context.Add(member.TenantId, member.EventId, isIn.Id, isIn.Number, RoomHistoryAction.StaffEntered, "Role", null, context.RoleName(member.RoleId), member.Id, member.FullName, member.Cpf);
            return;
        }

        if (isIn is null || entry.State != EntityState.Modified)
            return;
        void Changed(string field, string? before, string? after)
        {
            if (before != after)
                context.Add(member.TenantId, member.EventId, isIn.Id, isIn.Number, RoomHistoryAction.StaffChanged, field, before, after, member.Id, member.FullName, member.Cpf);
        }

        Changed("FullName", beforeName, member.FullName);
        Changed("Cpf", beforeCpf.Value, member.Cpf.Value);
        Changed("Role", beforeRole, context.RoleName(member.RoleId));
        Changed("Attendance", Attendance(original.GetValue<AttendanceStatus>(nameof(EventStaffMember.Attendance))), Attendance(member.Attendance));
        Changed("Allocated", YesNo(original.GetValue<bool>(nameof(EventStaffMember.IsAllocated))), YesNo(member.IsAllocated));
        Changed("Notes", original.GetValue<string?>(nameof(EventStaffMember.Notes)), member.Notes);
    }

    private static string Attendance(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "Presente",
        AttendanceStatus.Absent => "Ausente",
        _ => "Não informado",
    };

    private static string YesNo(bool value) => value ? "Sim" : "Não";

    private static string? Text(object? value) => value switch
    {
        null => null,
        RoomServiceType.Specialized => "Especializado",
        RoomServiceType.Regular => "Regular",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    private async Task<(Guid? UserId, string Name)> ActorAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        if (http?.User.Identity?.IsAuthenticated == true
            && http.GetEndpoint()?.Metadata.GetMetadata<PublicTenantByEventLinkAttribute>() is null
            && Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var name = await dbContext.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.DisplayName).SingleOrDefaultAsync(cancellationToken);
            return (userId, name ?? SystemActor);
        }

        return (null, http?.GetEndpoint()?.Metadata.GetMetadata<PublicTenantByEventLinkAttribute>() is not null ? PublicLinkActor : SystemActor);
    }

    /// <summary>Salas e funções necessárias para interpretar a gravação, e os registros produzidos.</summary>
    private sealed class Context(AppDbContext dbContext, (Guid? UserId, string Name) actor, DateTimeOffset now)
    {
        private readonly Dictionary<Guid, RoomInfo> _rooms = [];
        private readonly Dictionary<(Guid EventId, string Key), RoomInfo> _byNumber = [];
        private Dictionary<Guid, string> _roles = [];
        private readonly DateTimeOffset _idBase = DateTimeOffset.UtcNow;

        /// <summary>
        /// UUID v7 com 1 ms a mais por registro: dentro da mesma gravação a ordem dos ids é a ordem em que os registros foram gerados
        /// (o UUID v7 comum é aleatório dentro do mesmo milissegundo).
        /// </summary>
        private Guid NextId() => Guid.CreateVersion7(_idBase.AddMilliseconds(Entries.Count));

        public List<EventRoomHistoryEntry> Entries { get; } = [];

        public async Task LoadAsync(List<EntityEntry<EventRoom>> rooms, List<EntityEntry<EventStaffMember>> staff, CancellationToken cancellationToken)
        {
            var eventIds = staff.Select(e => e.Entity.EventId).Concat(rooms.Select(e => e.Entity.EventId)).ToHashSet();
            var positionRoomIds = dbContext.ChangeTracker.Entries<EventRoomPosition>().Select(e => e.Entity.RoomId).ToHashSet();
            foreach (var room in await dbContext.EventRooms.AsNoTracking()
                         .Where(r => eventIds.Contains(r.EventId) || positionRoomIds.Contains(r.Id))
                         .Select(r => new { r.Id, r.EventId, r.Number, r.NormalizedNumber })
                         .ToListAsync(cancellationToken))
                Register(new RoomInfo(room.Id, room.EventId, room.Number, EntityState.Unchanged), room.NormalizedNumber);

            // A gravação atual prevalece sobre o banco: número novo e antigo levam à mesma sala (renumeração não é troca de sala).
            foreach (var entry in dbContext.ChangeTracker.Entries<EventRoom>())
            {
                var info = new RoomInfo(entry.Entity.Id, entry.Entity.EventId, entry.Entity.Number, entry.State);
                _rooms[info.Id] = info;
                if (entry.State != EntityState.Added)
                    _byNumber[(info.EventId, entry.OriginalValues.GetValue<string>(nameof(EventRoom.NormalizedNumber)))] = info;
                if (entry.State != EntityState.Deleted)
                    _byNumber[(info.EventId, entry.Entity.NormalizedNumber)] = info;
            }

            _roles = await dbContext.StaffRoles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
        }

        public RoomInfo? Room(Guid roomId) => _rooms.GetValueOrDefault(roomId);

        public RoomInfo? RoomOf(Guid eventId, string? normalizedRoom) =>
            normalizedRoom is null ? null : _byNumber.GetValueOrDefault((eventId, normalizedRoom)) is { State: not EntityState.Added } room ? room : null;

        public string? RoleName(Guid? roleId) => roleId is { } id ? _roles.GetValueOrDefault(id) : null;

        public void Add(Guid tenantId, Guid eventId, Guid roomId, string roomNumber, RoomHistoryAction action, string? field = null, string? before = null,
            string? after = null, Guid? staffId = null, string? staffName = null, Cpf? staffCpf = null) =>
            Entries.Add(EventRoomHistoryEntry.Create(tenantId, eventId, roomId, roomNumber, now, NextId(), actor.UserId, actor.Name, action, field, before, after,
                staffId, staffName, staffCpf));

        private void Register(RoomInfo info, string normalizedNumber)
        {
            _rooms[info.Id] = info;
            _byNumber[(info.EventId, normalizedNumber)] = info;
        }
    }

    private sealed record RoomInfo(Guid Id, Guid EventId, string Number, EntityState State);
}
