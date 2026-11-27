using System.Buffers.Text;
using System.Security.Cryptography;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>
/// Evento (ex.: aplicação do ENEM em um local) ao qual salas e colaboradores são vinculados.
/// Salas e colaboradores referenciam o evento por identidade.
/// </summary>
public sealed class Event : ITenantOwned
{
    /// <summary>Tamanho máximo do nome.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Tamanho máximo do local.</summary>
    public const int LocationMaxLength = 200;

    /// <summary>Tamanho do código do link de inscrição (24 bytes aleatórios em base64url).</summary>
    public const int RegistrationCodeLength = 32;

    private const int RegistrationCodeBytes = 24;

    /// <summary>Validade do link de inscrição, contada da geração ou renovação e limitada ao dia do evento.</summary>
    public static readonly TimeSpan RegistrationLifetime = TimeSpan.FromDays(7);

    // O evento termina no fim do dia no horário de Brasília (sem horário de verão desde 2019).
    private static readonly TimeSpan BrasiliaOffset = TimeSpan.FromHours(-3);

    private Event()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <summary>Nome do evento.</summary>
    public string Name { get; private set; }

    /// <summary>Nome normalizado para busca.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Data de realização.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Local de realização (opcional).</summary>
    public string? Location { get; private set; }

    /// <summary>Código aleatório do link público de inscrição, sem relação com o Id do evento; nulo até a coordenação gerar o link.</summary>
    public string? RegistrationCode { get; private set; }

    /// <summary>Instante (UTC) em que o link deixa de valer.</summary>
    public DateTimeOffset? RegistrationExpiresAt { get; private set; }

    /// <summary>Indica se a coordenação mantém as inscrições pelo link liberadas (ver também <see cref="AcceptsRegistrationsAt"/>).</summary>
    public bool RegistrationsEnabled { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Cria um evento validado no tenant.</summary>
    public static Result<Event> Create(Guid tenantId, string? name, DateOnly date, string? location, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var entity = new Event
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            RegistrationsEnabled = true,
            CreatedAt = now,
        };
        var applied = entity.Apply(name, date, location, now);
        return applied.IsSuccess ? Result<Event>.Success(entity) : Result<Event>.Failure(applied.ErrorMessage!, applied.ErrorStatusCode);
    }

    /// <summary>Altera os dados do evento.</summary>
    public Result<Unit> Update(string? name, DateOnly date, string? location, DateTimeOffset now) =>
        Apply(name, date, location, now);

    /// <summary>
    /// Gera um link novo (o anterior deixa de existir) ou renova a validade do atual, liberando as inscrições.
    /// Vale <see cref="RegistrationLifetime"/>, sem passar do dia do evento.
    /// </summary>
    public Result<Unit> IssueRegistrationLink(bool keepCode, DateTimeOffset now)
    {
        if (IsPastAt(now))
            return Result<Unit>.Failure("A data do evento já passou: não é possível gerar link de inscrição.", 400);
        if (keepCode && RegistrationCode is null)
            return Result<Unit>.Failure("Este evento ainda não tem link. Gere um link novo.", 400);

        if (!keepCode)
            RegistrationCode = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RegistrationCodeBytes));
        var endOfEvent = new DateTimeOffset(Date.AddDays(1).ToDateTime(TimeOnly.MinValue), BrasiliaOffset).ToUniversalTime();
        var expiresAt = now.Add(RegistrationLifetime).ToUniversalTime();
        RegistrationExpiresAt = expiresAt < endOfEvent ? expiresAt : endOfEvent;
        RegistrationsEnabled = true;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }

    /// <summary>Indica se o prazo do link terminou (ou se ele nunca foi gerado).</summary>
    public bool IsRegistrationExpiredAt(DateTimeOffset now) => RegistrationExpiresAt is null || now >= RegistrationExpiresAt;

    /// <summary>Libera ou encerra as inscrições pelo link.</summary>
    public void SetRegistrationsEnabled(bool enabled, DateTimeOffset now)
    {
        RegistrationsEnabled = enabled;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Registra que as vagas sem sala mudaram (renova a versão conferida nas edições concorrentes).</summary>
    public void PositionsChanged(DateTimeOffset now)
    {
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Indica se a data do evento já passou (no horário de Brasília).</summary>
    public bool IsPastAt(DateTimeOffset now) => TodayAt(now) > Date;

    /// <summary>Data de hoje no horário de Brasília, referência para dizer se um evento já passou.</summary>
    public static DateOnly TodayAt(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(BrasiliaOffset).DateTime);

    /// <summary>Indica se o link aceita inscrições: liberadas pela coordenação, dentro do prazo do link e até o dia do evento, inclusive.</summary>
    public bool AcceptsRegistrationsAt(DateTimeOffset now) => RegistrationsEnabled && !IsPastAt(now) && !IsRegistrationExpiredAt(now);

    private Result<Unit> Apply(string? name, DateOnly date, string? location, DateTimeOffset now)
    {
        var cleanName = SearchText.CollapseSpacesOrNull(name);
        if (cleanName is null)
            return Result<Unit>.Failure("Informe o nome do evento.", 400);
        if (cleanName.Length > NameMaxLength)
            return Result<Unit>.Failure($"O nome do evento deve ter no máximo {NameMaxLength} caracteres.", 400);
        if (date == default)
            return Result<Unit>.Failure("Informe a data do evento.", 400);

        var cleanLocation = SearchText.CollapseSpacesOrNull(location);
        if (cleanLocation?.Length > LocationMaxLength)
            return Result<Unit>.Failure($"O local deve ter no máximo {LocationMaxLength} caracteres.", 400);

        Name = cleanName;
        NormalizedName = SearchText.Normalize(cleanName);
        Date = date;
        Location = cleanLocation;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }
}
