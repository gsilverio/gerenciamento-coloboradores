using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Collaborators;

/// <summary>
/// Cadastro pendente: nome e CPF que a empresa importou, sem contato, endereço nem aceite do uso dos dados. É só do tenant
/// (não cria a pessoa global nem vínculo) e deixa de existir quando a própria pessoa conclui o cadastro.
/// </summary>
public sealed class PendingCollaborator : ITenantOwned
{
    private PendingCollaborator()
    {
        FullName = string.Empty;
        NormalizedName = string.Empty;
        Cpf = null!;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Nome informado pela empresa.</summary>
    public string FullName { get; private set; }

    /// <summary>Nome normalizado para busca.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>CPF (11 dígitos), único entre os pendentes do tenant.</summary>
    public Cpf Cpf { get; private set; }

    /// <summary>Instante da importação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Cria o pendente validado.</summary>
    public static Result<PendingCollaborator> Create(Guid tenantId, string? fullName, string? cpf, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var name = SearchText.CollapseSpacesOrNull(fullName);
        if (name is null)
            return Result<PendingCollaborator>.Failure("Informe o nome completo.", 400);
        if (name.Length > Collaborator.FullNameMaxLength)
            return Result<PendingCollaborator>.Failure($"O nome deve ter no máximo {Collaborator.FullNameMaxLength} caracteres.", 400);
        var parsed = Cpf.Create(cpf);
        if (!parsed.IsSuccess)
            return Result<PendingCollaborator>.Failure(parsed.ErrorMessage!, parsed.ErrorStatusCode);

        return Result<PendingCollaborator>.Success(new PendingCollaborator
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            FullName = name,
            NormalizedName = SearchText.Normalize(name),
            Cpf = parsed.Value,
            CreatedAt = now,
        });
    }
}
