using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>Tipo de atendimento da sala.</summary>
public enum RoomServiceType
{
    /// <summary>Atendimento regular.</summary>
    Regular,

    /// <summary>Atendimento especializado (ledor, transcritor, Libras...).</summary>
    Specialized,
}

/// <summary>
/// Sala de um evento, com capacidade e vagas por função. O número é único no evento (sem diferenciar acentos/caixa) e é o que
/// liga a sala às pessoas: quem tem esse número em <see cref="EventStaffMember.Room"/> está na sala.
/// </summary>
public sealed class EventRoom : ITenantOwned
{
    /// <summary>Tamanho máximo do bloco e do andar.</summary>
    public const int PlaceMaxLength = 50;

    /// <summary>Tamanho máximo da observação.</summary>
    public const int NotesMaxLength = 500;

    /// <summary>Capacidade máxima aceita.</summary>
    public const int MaxParticipants = 10_000;

    /// <summary>Mínimo de vagas por sala (por padrão, um chefe e um fiscal).</summary>
    public const int MinPositions = 2;

    /// <summary>Máximo de vagas de uma mesma função na sala.</summary>
    public const int MaxQuantityPerRole = 50;

    private readonly List<EventRoomPosition> _positions = [];

    private EventRoom()
    {
        Number = string.Empty;
        NormalizedNumber = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Evento da sala.</summary>
    public Guid EventId { get; private set; }

    /// <summary>Número real da sala (ex.: "101").</summary>
    public string Number { get; private set; }

    /// <summary>Número normalizado, usado na unicidade e na ligação com as pessoas.</summary>
    public string NormalizedNumber { get; private set; }

    /// <summary>Participantes (capacidade), quando informado.</summary>
    public int? Participants { get; private set; }

    /// <summary>Bloco.</summary>
    public string? Block { get; private set; }

    /// <summary>Andar.</summary>
    public string? Floor { get; private set; }

    /// <summary>Tipo de atendimento.</summary>
    public RoomServiceType ServiceType { get; private set; }

    /// <summary>Observação.</summary>
    public string? Notes { get; private set; }

    /// <summary>Vagas por função.</summary>
    public IReadOnlyList<EventRoomPosition> Positions => _positions;

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Cria uma sala validada. A existência das funções e a unicidade do número são verificadas pelo handler.</summary>
    public static Result<EventRoom> Create(Guid tenantId, Guid eventId, EventRoomData data, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var room = new EventRoom { Id = Guid.CreateVersion7(), TenantId = tenantId, EventId = eventId, CreatedAt = now };
        var applied = room.Update(data, now);
        return applied.IsSuccess ? Result<EventRoom>.Success(room) : Result<EventRoom>.Failure(applied.ErrorMessage!, applied.ErrorStatusCode);
    }

    /// <summary>Altera os dados e as vagas da sala.</summary>
    public Result<Unit> Update(EventRoomData data, DateTimeOffset now)
    {
        var number = SearchText.CollapseSpacesOrNull(data.Number);
        if (number is null)
            return Result<Unit>.Failure("Informe o número da sala.", 400);
        if (number.Length > EventStaffMember.RoomMaxLength)
            return Result<Unit>.Failure($"O número da sala deve ter no máximo {EventStaffMember.RoomMaxLength} caracteres.", 400);
        if (data.Participants is < 1 or > MaxParticipants)
            return Result<Unit>.Failure($"Participantes da sala {number}: informe de 1 a {MaxParticipants}.", 400);
        var block = SearchText.CollapseSpacesOrNull(data.Block);
        var floor = SearchText.CollapseSpacesOrNull(data.Floor);
        if (block?.Length > PlaceMaxLength || floor?.Length > PlaceMaxLength)
            return Result<Unit>.Failure($"Bloco e andar devem ter no máximo {PlaceMaxLength} caracteres.", 400);
        if (!Enum.IsDefined(data.ServiceType))
            return Result<Unit>.Failure("Tipo de atendimento inválido.", 400);
        var notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        if (notes?.Length > NotesMaxLength)
            return Result<Unit>.Failure($"A observação deve ter no máximo {NotesMaxLength} caracteres.", 400);

        if (data.Positions.Any(p => p.Quantity is < 1 or > MaxQuantityPerRole))
            return Result<Unit>.Failure($"Cada função da sala deve ter de 1 a {MaxQuantityPerRole} vagas.", 400);
        if (data.Positions.Select(p => p.RoleId).Distinct().Count() != data.Positions.Count)
            return Result<Unit>.Failure("Função repetida nas vagas da sala. Aumente a quantidade em vez de repetir.", 400);
        if (data.Positions.Sum(p => p.Quantity) < MinPositions)
            return Result<Unit>.Failure($"A sala deve ter pelo menos {MinPositions} vagas.", 400);

        Number = number;
        NormalizedNumber = SearchText.Normalize(number);
        Participants = data.Participants;
        Block = block;
        Floor = floor;
        ServiceType = data.ServiceType;
        Notes = notes;
        _positions.RemoveAll(current => data.Positions.All(p => p.RoleId != current.RoleId));
        foreach (var position in data.Positions)
        {
            var current = _positions.Find(p => p.RoleId == position.RoleId);
            if (current is null)
                _positions.Add(EventRoomPosition.Create(TenantId, Id, position.RoleId, position.Quantity));
            else
                current.ChangeQuantity(position.Quantity);
        }

        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }
}

/// <summary>Vagas de uma função numa sala. Só existe dentro da sala (<see cref="EventRoom"/>).</summary>
public sealed class EventRoomPosition : ITenantOwned
{
    private EventRoomPosition()
    {
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Sala.</summary>
    public Guid RoomId { get; private set; }

    /// <summary>Função do catálogo.</summary>
    public Guid RoleId { get; private set; }

    /// <summary>Quantidade de vagas.</summary>
    public int Quantity { get; private set; }

    internal static EventRoomPosition Create(Guid tenantId, Guid roomId, Guid roleId, int quantity) =>
        new() { Id = Guid.CreateVersion7(), TenantId = tenantId, RoomId = roomId, RoleId = roleId, Quantity = quantity };

    internal void ChangeQuantity(int quantity) => Quantity = quantity;
}

/// <summary>Dados editáveis da sala.</summary>
/// <param name="Number">Número real.</param>
/// <param name="Participants">Capacidade (opcional).</param>
/// <param name="Block">Bloco.</param>
/// <param name="Floor">Andar.</param>
/// <param name="ServiceType">Tipo de atendimento.</param>
/// <param name="Notes">Observação.</param>
/// <param name="Positions">Vagas por função.</param>
public sealed record EventRoomData(
    string? Number, int? Participants, string? Block, string? Floor, RoomServiceType ServiceType, string? Notes, IReadOnlyList<RoomPositionData> Positions);

/// <summary>Vagas de uma função.</summary>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="Quantity">Quantidade.</param>
public sealed record RoomPositionData(Guid RoleId, int Quantity);
