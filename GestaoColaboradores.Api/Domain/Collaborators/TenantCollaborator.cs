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

    /// <summary>Incluída pela coordenação a partir do cadastro feito em outro tenant; aguarda o aceite da pessoa.</summary>
    Coordination,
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

    /// <summary>Função de interesse (1ª opção) no catálogo deste tenant, quando informada.</summary>
    public Guid? PreferredRoleId { get; private set; }

    /// <summary>2ª opção de função.</summary>
    public Guid? SecondRoleId { get; private set; }

    /// <summary>3ª opção de função.</summary>
    public Guid? ThirdRoleId { get; private set; }

    /// <summary>Pessoa de confiança da coordenação: ao se inscrever pelo link do evento é alocada automaticamente, se houver vaga.</summary>
    public bool IsFavorite { get; private set; }

    /// <summary>Instante (UTC) em que a pessoa aceitou o uso dos dados por este tenant; nulo enquanto não aceitou (contato e endereço ficam ocultos).</summary>
    public DateTimeOffset? ConsentAcceptedAt { get; private set; }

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
    public static Result<TenantCollaborator> SignUp(
        Guid tenantId, Guid collaboratorId, Guid? preferredRoleId, bool consentAccepted, DateTimeOffset now, Guid? secondRoleId = null, Guid? thirdRoleId = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        // Opções em ordem de preferência, sem lacunas.
        var ranked = new[] { preferredRoleId, secondRoleId, thirdRoleId }.OfType<Guid>().ToList();
        if (ranked.Contains(Guid.Empty))
            return Result<TenantCollaborator>.Failure("Função inválida.", 400);
        if (ranked.Distinct().Count() != ranked.Count)
            return Result<TenantCollaborator>.Failure("Escolha funções diferentes em cada opção.", 400);
        if (!consentAccepted)
            return Result<TenantCollaborator>.Failure(Collaborator.ConsentRequired, 400);

        return Result<TenantCollaborator>.Success(new TenantCollaborator
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            CollaboratorId = collaboratorId,
            PreferredRoleId = ranked.Count > 0 ? ranked[0] : null,
            SecondRoleId = ranked.Count > 1 ? ranked[1] : null,
            ThirdRoleId = ranked.Count > 2 ? ranked[2] : null,
            ConsentAcceptedAt = now,
            Source = CollaboratorLinkSource.SignUp,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        });
    }

    /// <summary>
    /// Inclui na base deste tenant, sem aceite, a pessoa já cadastrada em outro (inclusão pela coordenação). Os dados de contato
    /// só ficam visíveis aqui depois que a própria pessoa aceitar (<see cref="AcceptConsent"/>).
    /// </summary>
    public static TenantCollaborator AddedByCoordination(Guid tenantId, Guid collaboratorId, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        return new TenantCollaborator
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            CollaboratorId = collaboratorId,
            Source = CollaboratorLinkSource.Coordination,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Registra o aceite da própria pessoa, se ainda não houver.</summary>
    public void AcceptConsent(DateTimeOffset now)
    {
        if (ConsentAcceptedAt is not null)
            return;
        ConsentAcceptedAt = now;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Funções de interesse em ordem de preferência (a exclusão de uma função do catálogo só a retira da lista).</summary>
    public IReadOnlyList<Guid> RankedRoles() => new[] { PreferredRoleId, SecondRoleId, ThirdRoleId }.OfType<Guid>().ToList();

    /// <summary>Marca ou desmarca a pessoa como favorita desta empresa. Não altera inscrições já feitas.</summary>
    public void SetFavorite(bool favorite, DateTimeOffset now)
    {
        if (IsFavorite == favorite)
            return;
        IsFavorite = favorite;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }
}
