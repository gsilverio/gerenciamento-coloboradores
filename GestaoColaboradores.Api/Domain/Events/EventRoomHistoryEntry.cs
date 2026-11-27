using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>O que aconteceu na sala.</summary>
public enum RoomHistoryAction
{
    /// <summary>Sala criada: primeiro registro do histórico.</summary>
    RoomCreated,

    /// <summary>Dado da sala alterado (campo em <see cref="EventRoomHistoryEntry.Field"/>).</summary>
    RoomChanged,

    /// <summary>Vagas de uma função incluídas na sala.</summary>
    PositionAdded,

    /// <summary>Quantidade de vagas de uma função alterada.</summary>
    PositionChanged,

    /// <summary>Vagas de uma função retiradas da sala.</summary>
    PositionRemoved,

    /// <summary>Sala excluída.</summary>
    RoomDeleted,

    /// <summary>Pessoa passou a estar na sala.</summary>
    StaffEntered,

    /// <summary>Pessoa deixou a sala (outra sala, sem sala ou retirada do evento).</summary>
    StaffLeft,

    /// <summary>Dado de pessoa da sala alterado (campo em <see cref="EventRoomHistoryEntry.Field"/>).</summary>
    StaffChanged,
}

/// <summary>
/// Registro do histórico de uma sala, gravado na mesma transação da alteração e nunca alterado. Guarda os textos do momento (número da
/// sala, nomes, CPF e valores legíveis) para continuar compreensível depois de renumerações, exclusões e trocas de nome.
/// </summary>
public sealed class EventRoomHistoryEntry : ITenantOwned
{
    /// <summary>Tamanho máximo de valores e nomes guardados.</summary>
    public const int TextMaxLength = 500;

    private EventRoomHistoryEntry()
    {
        RoomNumber = string.Empty;
        ActorName = string.Empty;
    }

    /// <summary>Identificador (UUID v7, crescente na ordem em que os registros foram gerados).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Evento.</summary>
    public Guid EventId { get; private set; }

    /// <summary>Sala (sem chave estrangeira: o histórico sobrevive à exclusão da sala).</summary>
    public Guid RoomId { get; private set; }

    /// <summary>Número da sala no momento.</summary>
    public string RoomNumber { get; private set; }

    /// <summary>Instante (UTC).</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Usuário que fez a alteração; nulo quando veio do link público ou do sistema.</summary>
    public Guid? ActorUserId { get; private set; }

    /// <summary>Nome de quem fez a alteração, no momento ("Link de inscrição" ou "Sistema" sem usuário).</summary>
    public string ActorName { get; private set; }

    /// <summary>O que aconteceu.</summary>
    public RoomHistoryAction Action { get; private set; }

    /// <summary>Campo alterado (nome do membro C#, ex.: <c>Participants</c>, <c>Attendance</c>), quando houver.</summary>
    public string? Field { get; private set; }

    /// <summary>Valor anterior, legível.</summary>
    public string? OldValue { get; private set; }

    /// <summary>Valor novo, legível.</summary>
    public string? NewValue { get; private set; }

    /// <summary>Alocação da pessoa envolvida, quando houver.</summary>
    public Guid? StaffMemberId { get; private set; }

    /// <summary>Nome da pessoa no momento.</summary>
    public string? StaffName { get; private set; }

    /// <summary>CPF da pessoa no momento.</summary>
    public Cpf? StaffCpf { get; private set; }

    /// <summary>Cria o registro. Textos longos são cortados no limite.</summary>
    public static EventRoomHistoryEntry Create(
        Guid tenantId, Guid eventId, Guid roomId, string roomNumber, DateTimeOffset now, Guid id, Guid? actorUserId, string actorName,
        RoomHistoryAction action, string? field = null, string? oldValue = null, string? newValue = null,
        Guid? staffMemberId = null, string? staffName = null, Cpf? staffCpf = null) =>
        new()
        {
            Id = id,
            TenantId = tenantId,
            EventId = eventId,
            RoomId = roomId,
            RoomNumber = roomNumber,
            OccurredAt = now,
            ActorUserId = actorUserId,
            ActorName = Cut(actorName)!,
            Action = action,
            Field = field,
            OldValue = Cut(oldValue),
            NewValue = Cut(newValue),
            StaffMemberId = staffMemberId,
            StaffName = Cut(staffName),
            StaffCpf = staffCpf,
        };

    private static string? Cut(string? value) => value is { Length: > TextMaxLength } ? value[..TextMaxLength] : value;
}
