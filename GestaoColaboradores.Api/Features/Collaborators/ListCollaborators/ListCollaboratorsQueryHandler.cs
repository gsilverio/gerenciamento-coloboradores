using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;

/// <summary>Filtros da base de colaboradores.</summary>
/// <param name="Search">Trecho do nome (sem diferenciar acentos/caixa) ou CPF completo.</param>
/// <param name="PreferredRoleId">Função de interesse (em qualquer uma das opções).</param>
/// <param name="City">Cidade (comparação exata sem diferenciar acentos/caixa).</param>
/// <param name="State">UF.</param>
/// <param name="NotInEventId">Exclui quem já está alocado neste evento (mesmo CPF), para o vínculo.</param>
/// <param name="Favorite">Somente favoritos (true) ou não favoritos (false).</param>
/// <param name="Pending">Somente cadastros pendentes (true) ou concluídos (false). Filtros por dado que o pendente não tem (função, cidade, UF, favorito) o excluem.</param>
public sealed record ListCollaboratorsQuery(string? Search, Guid? PreferredRoleId, string? City, string? State, Guid? NotInEventId, bool? Favorite, bool? Pending);

/// <summary>Colaborador da base.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF (11 dígitos).</param>
/// <param name="Phone">Telefone (dígitos com DDD).</param>
/// <param name="PreferredRoleId">Função de interesse.</param>
/// <param name="PreferredRoleName">Nome atual da função de interesse.</param>
/// <param name="PostalCode">CEP (8 dígitos).</param>
/// <param name="Street">Logradouro.</param>
/// <param name="Number">Número.</param>
/// <param name="Complement">Complemento.</param>
/// <param name="District">Bairro.</param>
/// <param name="City">Cidade.</param>
/// <param name="State">UF.</param>
/// <param name="Notes">Observação do colaborador.</param>
/// <param name="EventCount">Quantidade de eventos em que já foi vinculado pela base.</param>
/// <param name="CreatedAt">Instante do cadastro.</param>
/// <param name="PreferredRoles">Funções de interesse em ordem de preferência.</param>
/// <param name="IsFavorite">Favorito da empresa.</param>
/// <param name="AwaitingConsent">Incluído pela coordenação a partir de cadastro de outra empresa: contato e endereço ficam ocultos até a pessoa aceitar.</param>
/// <param name="IsPending">Cadastro pendente: só nome e CPF importados; contato e endereço vêm nulos.</param>
public sealed record CollaboratorResponse(
    Guid Id,
    string FullName,
    string Cpf,
    string? Phone,
    Guid? PreferredRoleId,
    string? PreferredRoleName,
    string? PostalCode,
    string? Street,
    string? Number,
    string? Complement,
    string? District,
    string? City,
    string? State,
    string? Notes,
    int EventCount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<RoleOptionResponse> PreferredRoles,
    bool IsFavorite,
    bool IsPending,
    bool AwaitingConsent = false);

/// <summary>Lista a base (cadastros concluídos e pendentes) em ordem alfabética.</summary>
public sealed class ListCollaboratorsQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página filtrada.</summary>
    public async Task<Result<Page<CollaboratorResponse>>> HandleAsync(ListCollaboratorsQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        // A base do tenant são as pessoas (globais) com vínculo no tenant ativo; o vínculo é filtrado por tenant.
        var links = dbContext.TenantCollaborators.AsNoTracking();
        if (query.PreferredRoleId is { } roleId)
            links = links.Where(link => link.PreferredRoleId == roleId || link.SecondRoleId == roleId || link.ThirdRoleId == roleId);
        if (query.Favorite is { } favorite)
            links = links.Where(link => link.IsFavorite == favorite);
        var collaborators = dbContext.Collaborators.AsNoTracking()
            .Where(c => links.Any(link => link.CollaboratorId == c.Id));
        var pendings = dbContext.PendingCollaborators.AsNoTracking();
        if (query.Pending == true)
            collaborators = collaborators.Where(_ => false);
        if (query.Pending == false || query.PreferredRoleId is not null || query.Favorite is not null
            || !string.IsNullOrWhiteSpace(query.State) || !string.IsNullOrWhiteSpace(query.City))
            pendings = pendings.Where(_ => false);

        if (!string.IsNullOrWhiteSpace(query.State))
        {
            var state = query.State.Trim().ToUpperInvariant();
            collaborators = collaborators.Where(c => c.State == state);
        }
        if (SearchText.CollapseSpacesOrNull(query.City) is { } city)
        {
            var normalizedCity = SearchText.Normalize(city);
            collaborators = collaborators.Where(c => c.NormalizedCity == normalizedCity);
        }
        if (query.NotInEventId is { } eventId)
        {
            var staff = dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId);
            collaborators = collaborators.Where(c => !staff.Any(s => s.Cpf == c.Cpf));
            pendings = pendings.Where(p => !staff.Any(s => s.Cpf == p.Cpf));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var cpf = Cpf.Create(query.Search);
            if (cpf.IsSuccess)
            {
                var value = cpf.Value;
                collaborators = collaborators.Where(c => c.Cpf == value);
                pendings = pendings.Where(p => p.Cpf == value);
            }
            else
            {
                var term = SearchText.Normalize(query.Search);
                collaborators = collaborators.Where(c => c.NormalizedName.Contains(term));
                pendings = pendings.Where(p => p.NormalizedName.Contains(term));
            }
        }

        // Concluídos e pendentes numa única ordem alfabética: pagina as chaves e carrega os dados só da página.
        var keys = await collaborators.Select(c => new { c.Id, c.NormalizedName })
            .Concat(pendings.Select(p => new { p.Id, p.NormalizedName }))
            .OrderBy(k => k.NormalizedName).ThenBy(k => k.Id)
            .ToPageAsync(pagination, cancellationToken);
        var ids = keys.Items.Select(k => k.Id).ToList();

        var roles = dbContext.StaffRoles.AsNoTracking();
        var allocations = dbContext.EventStaffMembers.AsNoTracking();
        var items = await (
                from c in dbContext.Collaborators.AsNoTracking()
                join link in dbContext.TenantCollaborators.AsNoTracking() on c.Id equals link.CollaboratorId
                join role in roles on link.PreferredRoleId equals role.Id into preferred
                from role in preferred.DefaultIfEmpty()
                where ids.Contains(c.Id)
                select new CollaboratorResponse(
                    c.Id,
                    c.FullName,
                    c.Cpf.Value,
                    c.Phone.Value,
                    link.PreferredRoleId,
                    role == null ? null : role.Name,
                    c.PostalCode,
                    c.Street,
                    c.Number,
                    c.Complement,
                    c.District,
                    c.City,
                    c.State,
                    c.Notes,
                    allocations.Count(s => s.CollaboratorId == c.Id),
                    c.CreatedAt,
                    RoleOptionResponse.Ranked(
                        link.PreferredRoleId, role == null ? null : role.Name,
                        link.SecondRoleId, roles.Where(r => r.Id == link.SecondRoleId).Select(r => r.Name).FirstOrDefault(),
                        link.ThirdRoleId, roles.Where(r => r.Id == link.ThirdRoleId).Select(r => r.Name).FirstOrDefault()),
                    link.IsFavorite,
                    false,
                    link.ConsentAcceptedAt == null))
            .ToListAsync(cancellationToken);
        items = items.Select(item => item.AwaitingConsent
                ? item with { Phone = null, PostalCode = null, Street = null, Number = null, Complement = null, District = null, City = null, State = null, Notes = null }
                : item)
            .ToList();
        items.AddRange(await dbContext.PendingCollaborators.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new CollaboratorResponse(p.Id, p.FullName, p.Cpf.Value, null, null, null, null, null, null, null, null, null, null, null,
                allocations.Count(s => s.Cpf == p.Cpf), p.CreatedAt, Array.Empty<RoleOptionResponse>(), false, true))
            .ToListAsync(cancellationToken));

        var byId = items.ToDictionary(item => item.Id);
        var ordered = ids.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
        return Result<Page<CollaboratorResponse>>.Success(new Page<CollaboratorResponse>(ordered, keys.PageNumber, keys.PageSize, keys.TotalCount));
    }
}
