using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Roles;

/// <summary>
/// Função exercida por colaboradores nos eventos (ex.: "Chefe de sala", "Fiscal de banheiro", "Ledor – Inglês").
/// Catálogo global, reutilizado por todos os eventos. O nome é único (sem diferenciar acentos/caixa).
/// </summary>
public sealed class StaffRole : ITenantOwned
{
    /// <summary>Tamanho máximo do nome.</summary>
    public const int NameMaxLength = 80;

    /// <summary>Tamanho máximo da descrição.</summary>
    public const int DescriptionMaxLength = 300;

    private StaffRole()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <summary>Nome da função.</summary>
    public string Name { get; private set; }

    /// <summary>Nome normalizado, usado na unicidade e na busca.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Descrição opcional (atribuições, requisitos como certificado de ledor etc.).</summary>
    public string? Description { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Cria uma função validada no catálogo do tenant.</summary>
    public static Result<StaffRole> Create(Guid tenantId, string? name, string? description, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var role = new StaffRole { Id = Guid.CreateVersion7(), TenantId = tenantId, CreatedAt = now };
        var applied = role.Apply(name, description, now);
        return applied.IsSuccess ? Result<StaffRole>.Success(role) : Result<StaffRole>.Failure(applied.ErrorMessage!, applied.ErrorStatusCode);
    }

    /// <summary>Altera nome e descrição. A alteração se reflete em todas as alocações que usam a função.</summary>
    public Result<Unit> Update(string? name, string? description, DateTimeOffset now) => Apply(name, description, now);

    private Result<Unit> Apply(string? name, string? description, DateTimeOffset now)
    {
        var cleanName = SearchText.CollapseSpacesOrNull(name);
        if (cleanName is null)
            return Result<Unit>.Failure("Informe o nome da função.", 400);
        if (cleanName.Length > NameMaxLength)
            return Result<Unit>.Failure($"O nome da função deve ter no máximo {NameMaxLength} caracteres.", 400);

        var cleanDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (cleanDescription?.Length > DescriptionMaxLength)
            return Result<Unit>.Failure($"A descrição deve ter no máximo {DescriptionMaxLength} caracteres.", 400);

        Name = cleanName;
        NormalizedName = SearchText.Normalize(cleanName);
        Description = cleanDescription;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<Unit>.Success(Unit.Value);
    }
}
