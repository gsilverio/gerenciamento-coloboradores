using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Collaborators;

/// <summary>Como a pessoa passou a fazer parte da base do tenant.</summary>
public enum CollaboratorLinkSource
{
    /// <summary>Pelo "Trabalhe Conosco" do próprio tenant.</summary>
    SignUp,

    /// <summary>Cadastro anterior ao multi-tenant, atribuído ao tenant padrão pela migração.</summary>
    Migration,
}

/// <summary>
/// Vínculo de uma pessoa da base global (<see cref="Collaborator"/>) com um tenant. Guarda o que é de cada empresa:
/// a função de interesse (do catálogo deste tenant) e o aceite do uso dos dados dado a este tenant.
/// O tenant só enxerga pessoas com vínculo.
/// </summary>
public sealed class TenantCollaborator : ITenantOwned
{
    private TenantCollaborator()
    {
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Pessoa da base global.</summary>
    public Guid CollaboratorId { get; private set; }

    /// <summary>Função de interesse no catálogo deste tenant, quando informada.</summary>
    public Guid? PreferredRoleId { get; private set; }

    /// <summary>Instante (UTC) em que a pessoa aceitou o uso dos dados por este tenant.</summary>
    public DateTimeOffset ConsentAcceptedAt { get; private set; }

    /// <summary>Origem do vínculo.</summary>
    public CollaboratorLinkSource Source { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Vincula a pessoa ao tenant pelo autocadastro. Exige o aceite; a existência da função no catálogo
    /// do tenant e a unicidade do vínculo são verificadas pelo handler.
    /// </summary>
    public static Result<TenantCollaborator> SignUp(Guid tenantId, Guid collaboratorId, Guid? preferredRoleId, bool consentAccepted, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        if (preferredRoleId == Guid.Empty)
            return Result<TenantCollaborator>.Failure("Função inválida.", 400);
        if (!consentAccepted)
            return Result<TenantCollaborator>.Failure(Collaborator.ConsentRequired, 400);

        return Result<TenantCollaborator>.Success(new TenantCollaborator
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            CollaboratorId = collaboratorId,
            PreferredRoleId = preferredRoleId,
            ConsentAcceptedAt = now,
            Source = CollaboratorLinkSource.SignUp,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        });
    }
}
