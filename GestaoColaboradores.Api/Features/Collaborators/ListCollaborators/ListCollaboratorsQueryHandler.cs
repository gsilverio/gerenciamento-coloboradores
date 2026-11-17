using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;

/// <summary>Filtros da base de colaboradores.</summary>
/// <param name="Search">Trecho do nome (sem diferenciar acentos/caixa) ou CPF completo.</param>
/// <param name="PreferredRoleId">Função de interesse.</param>
/// <param name="City">Cidade (comparação exata sem diferenciar acentos/caixa).</param>
/// <param name="State">UF.</param>
/// <param name="NotInEventId">Exclui quem já está alocado neste evento (mesmo CPF), para o vínculo.</param>
public sealed record ListCollaboratorsQuery(string? Search, Guid? PreferredRoleId, string? City, string? State, Guid? NotInEventId);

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
public sealed record CollaboratorResponse(
    Guid Id,
    string FullName,
    string Cpf,
    string Phone,
    Guid? PreferredRoleId,
    string? PreferredRoleName,
    string PostalCode,
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string State,
    string? Notes,
    int EventCount,
    DateTimeOffset CreatedAt);

/// <summary>Lista a base de colaboradores em ordem alfabética.</summary>
public sealed class ListCollaboratorsQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página filtrada.</summary>
    public async Task<Result<Page<CollaboratorResponse>>> HandleAsync(ListCollaboratorsQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        // A base do tenant são as pessoas (globais) com vínculo no tenant ativo; o vínculo é filtrado por tenant.
        var links = dbContext.TenantCollaborators.AsNoTracking();
        if (query.PreferredRoleId is { } roleId)
            links = links.Where(link => link.PreferredRoleId == roleId);
        var collaborators = dbContext.Collaborators.AsNoTracking()
            .Where(c => links.Any(link => link.CollaboratorId == c.Id));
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
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var cpf = Cpf.Create(query.Search);
            if (cpf.IsSuccess)
            {
                var value = cpf.Value;
                collaborators = collaborators.Where(c => c.Cpf == value);
            }
            else
            {
                var term = SearchText.Normalize(query.Search);
                collaborators = collaborators.Where(c => c.NormalizedName.Contains(term));
            }
        }

        var roles = dbContext.StaffRoles.AsNoTracking();
        var allocations = dbContext.EventStaffMembers.AsNoTracking();
        var page = await (
                from c in collaborators
                join link in dbContext.TenantCollaborators.AsNoTracking() on c.Id equals link.CollaboratorId
                join role in roles on link.PreferredRoleId equals role.Id into preferred
                from role in preferred.DefaultIfEmpty()
                orderby c.NormalizedName, c.Id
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
                    c.CreatedAt))
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<CollaboratorResponse>>.Success(page);
    }
}
