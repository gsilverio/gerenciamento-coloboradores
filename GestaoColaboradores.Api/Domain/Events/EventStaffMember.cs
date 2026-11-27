using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>
/// Colaborador alocado em um evento: identificação (nome, CPF), função do catálogo, sala (texto livre, opcional —
/// fiscal de banheiro e volante não têm sala), presença e observação. O CPF é único dentro do evento.
/// </summary>
public sealed class EventStaffMember : ITenantOwned
{
    /// <summary>Tamanho máximo do nome completo.</summary>
    public const int FullNameMaxLength = 150;

    /// <summary>Tamanho máximo da sala.</summary>
    public const int RoomMaxLength = 50;

    /// <summary>Tamanho máximo da observação.</summary>
    public const int NotesMaxLength = 500;

    private EventStaffMember()
    {
        FullName = string.Empty;
        NormalizedName = string.Empty;
        Cpf = null!;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Evento ao qual o colaborador está alocado.</summary>
    public Guid EventId { get; private set; }

    /// <summary>Nome completo.</summary>
    public string FullName { get; private set; }

    /// <summary>Nome normalizado para busca.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>CPF (11 dígitos).</summary>
    public Cpf Cpf { get; private set; }

    /// <summary>Cadastro da base de colaboradores de onde a alocação foi copiada, quando vinculada pela base.</summary>
    public Guid? CollaboratorId { get; private set; }

    /// <summary>Função do catálogo (referência por identidade); vazia em pré-cadastros importados até ser atribuída.</summary>
    public Guid? RoleId { get; private set; }

    /// <summary>Sala (ex.: "101"), quando houver.</summary>
    public string? Room { get; private set; }

    /// <summary>Sala normalizada, usada em filtro, agrupamento e ordenação.</summary>
    public string? NormalizedRoom { get; private set; }

    /// <summary>Presença no dia do evento.</summary>
    public AttendanceStatus Attendance { get; private set; }

    /// <summary>Indica se a alocação foi confirmada (coluna "ALOCADO" da planilha de organização).</summary>
    public bool IsAllocated { get; private set; }

    /// <summary>Observação livre (ex.: "não vai", "está em outra coordenação").</summary>
    public string? Notes { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Aloca um colaborador no evento com presença pendente.
    /// A existência da função é verificada pelo handler, que conhece o catálogo.
    /// <paramref name="collaboratorId"/> referencia o cadastro da base de onde os dados foram copiados, quando houver.
    /// </summary>
    public static Result<EventStaffMember> Create(Guid tenantId, Guid eventId, StaffAssignmentData data, DateTimeOffset now, Guid? collaboratorId = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var member = new EventStaffMember
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            EventId = eventId,
            CollaboratorId = collaboratorId,
            Attendance = AttendanceStatus.Pending,
            CreatedAt = now,
        };
        var applied = member.Apply(data, now);
        return applied.IsSuccess
            ? Result<EventStaffMember>.Success(member)
            : Result<EventStaffMember>.Failure(applied.ErrorMessage!, applied.ErrorStatusCode);
    }

    /// <summary>Altera identificação, função, sala e observação. A presença é alterada por <see cref="RegisterAttendance"/>.</summary>
    public Result<Unit> Update(StaffAssignmentData data, DateTimeOffset now) => Apply(data, now);

    /// <summary>Registra a presença.</summary>
    public Result<Unit> RegisterAttendance(AttendanceStatus attendance, DateTimeOffset now)
    {
        if (!Enum.IsDefined(attendance))
            return Result<Unit>.Failure("Presença inválida.", 400);

        Attendance = attendance;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }

    /// <summary>Confirma ou desfaz a alocação.</summary>
    public void RegisterAllocation(bool allocated, DateTimeOffset now)
    {
        IsAllocated = allocated;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Associa a alocação (pré-cadastro digitado ou importado) ao cadastro da base da mesma pessoa, mantendo os demais dados.</summary>
    public void LinkCollaborator(Guid collaboratorId, DateTimeOffset now) => LinkCollaborator(collaboratorId, fullName: null, now);

    /// <summary>
    /// Associa a alocação ao cadastro da base e, quando informado, adota o nome do cadastro (o importado pode estar abreviado ou
    /// sem acento). Nome inválido é ignorado: a alocação mantém o que já tinha.
    /// </summary>
    public void LinkCollaborator(Guid collaboratorId, string? fullName, DateTimeOffset now)
    {
        CollaboratorId = collaboratorId;
        var clean = SearchText.CollapseSpacesOrNull(fullName);
        if (clean is not null && clean.Length <= FullNameMaxLength)
        {
            FullName = clean;
            NormalizedName = SearchText.Normalize(clean);
        }
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Acompanha a renumeração da sala em que a pessoa está.</summary>
    public void FollowRoomNumber(string number, DateTimeOffset now)
    {
        Room = number;
        NormalizedRoom = NormalizeRoom(number);
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Normaliza uma sala para filtro e comparação.</summary>
    public static string? NormalizeRoom(string? room)
    {
        var clean = SearchText.CollapseSpacesOrNull(room);
        return clean is null ? null : SearchText.Normalize(clean);
    }

    private Result<Unit> Apply(StaffAssignmentData data, DateTimeOffset now)
    {
        var fullName = SearchText.CollapseSpacesOrNull(data.FullName);
        if (fullName is null)
            return Result<Unit>.Failure("Informe o nome completo.", 400);
        if (fullName.Length > FullNameMaxLength)
            return Result<Unit>.Failure($"O nome deve ter no máximo {FullNameMaxLength} caracteres.", 400);

        var cpf = Cpf.Create(data.Cpf);
        if (!cpf.IsSuccess)
            return Result<Unit>.Failure(cpf.ErrorMessage!, cpf.ErrorStatusCode);

        if (data.RoleId == Guid.Empty)
            return Result<Unit>.Failure("Função inválida.", 400);

        var room = SearchText.CollapseSpacesOrNull(data.Room);
        if (room?.Length > RoomMaxLength)
            return Result<Unit>.Failure($"A sala deve ter no máximo {RoomMaxLength} caracteres.", 400);

        var notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        if (notes?.Length > NotesMaxLength)
            return Result<Unit>.Failure($"A observação deve ter no máximo {NotesMaxLength} caracteres.", 400);

        FullName = fullName;
        NormalizedName = SearchText.Normalize(fullName);
        Cpf = cpf.Value;
        RoleId = data.RoleId;
        Room = room;
        NormalizedRoom = NormalizeRoom(room);
        Notes = notes;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }
}

/// <summary>Dados editáveis da alocação de um colaborador.</summary>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="RoleId">Função do catálogo (opcional).</param>
/// <param name="Room">Sala (opcional).</param>
/// <param name="Notes">Observação.</param>
public sealed record StaffAssignmentData(string? FullName, string? Cpf, Guid? RoleId, string? Room, string? Notes);
