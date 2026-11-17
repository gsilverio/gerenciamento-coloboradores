using System.Text.RegularExpressions;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;

namespace GestaoColaboradores.Api.Domain.Tenants;

/// <summary>
/// Empresa atendida pela aplicação. Dados de negócio pertencem a um tenant; usuários entram nele por
/// <see cref="TenantMembership"/>. O slug identifica o tenant nas rotas públicas (ex.: "Trabalhe Conosco").
/// </summary>
public sealed partial class Tenant
{
    /// <summary>Tamanho máximo do nome.</summary>
    public const int NameMaxLength = 120;

    /// <summary>Tamanho mínimo do slug.</summary>
    public const int SlugMinLength = 3;

    /// <summary>Tamanho máximo do slug.</summary>
    public const int SlugMaxLength = 40;

    private Tenant()
    {
        Name = string.Empty;
        Slug = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <summary>Nome de exibição.</summary>
    public string Name { get; private set; }

    /// <summary>Identificador público em minúsculas, números e hífen, único no sistema.</summary>
    public string Slug { get; private set; }

    /// <summary>Tenant inativo não aceita acesso nem cadastro público.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Cria um tenant ativo. A unicidade do slug é verificada pelo handler.</summary>
    public static Result<Tenant> Create(string? name, string? slug, DateTimeOffset now)
    {
        var cleanName = SearchText.CollapseSpacesOrNull(name);
        if (cleanName is null)
            return Result<Tenant>.Failure("Informe o nome da empresa.", 400);
        if (cleanName.Length > NameMaxLength)
            return Result<Tenant>.Failure($"O nome deve ter no máximo {NameMaxLength} caracteres.", 400);

        var cleanSlug = slug?.Trim();
        if (cleanSlug is null || !IsValidSlug(cleanSlug))
            return Result<Tenant>.Failure(
                $"O identificador deve ter de {SlugMinLength} a {SlugMaxLength} caracteres: letras minúsculas, números e hífen.", 400);

        return Result<Tenant>.Success(new Tenant
        {
            Id = Guid.CreateVersion7(),
            Name = cleanName,
            Slug = cleanSlug,
            IsActive = true,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        });
    }

    /// <summary>
    /// Altera nome e situação. O slug não muda (é o link público já divulgado). Empresa inativa: ninguém entra nela e o
    /// "Trabalhe Conosco" responde 404; os dados ficam preservados.
    /// </summary>
    /// <returns>Verdadeiro se algo mudou (só então a versão é renovada).</returns>
    public Result<bool> Update(string? name, bool isActive, DateTimeOffset now)
    {
        var cleanName = SearchText.CollapseSpacesOrNull(name);
        if (cleanName is null)
            return Result<bool>.Failure("Informe o nome da empresa.", 400);
        if (cleanName.Length > NameMaxLength)
            return Result<bool>.Failure($"O nome deve ter no máximo {NameMaxLength} caracteres.", 400);
        if (cleanName == Name && isActive == IsActive)
            return Result<bool>.Success(false);

        Name = cleanName;
        IsActive = isActive;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return Result<bool>.Success(true);
    }

    /// <summary>Indica se o texto é um slug válido (sem hífen nas pontas).</summary>
    public static bool IsValidSlug(string value) =>
        value.Length is >= SlugMinLength and <= SlugMaxLength && SlugPattern().IsMatch(value);

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}
