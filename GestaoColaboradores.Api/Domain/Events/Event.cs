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
        var entity = new Event { Id = Guid.CreateVersion7(), TenantId = tenantId, CreatedAt = now };
        var applied = entity.Apply(name, date, location, now);
        return applied.IsSuccess ? Result<Event>.Success(entity) : Result<Event>.Failure(applied.ErrorMessage!, applied.ErrorStatusCode);
    }

    /// <summary>Altera os dados do evento.</summary>
    public Result<Unit> Update(string? name, DateOnly date, string? location, DateTimeOffset now) =>
        Apply(name, date, location, now);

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
