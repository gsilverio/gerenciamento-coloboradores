using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.LookupCollaborator;

/// <summary>Consulta por CPF completo.</summary>
/// <param name="Cpf">CPF com ou sem máscara.</param>
public sealed record LookupCollaboratorQuery(string? Cpf);

/// <summary>Quem é a pessoa do CPF para a empresa ativa.</summary>
/// <param name="Status"><c>InBase</c> (base da empresa), <c>Pending</c> (pendente na empresa), <c>Registered</c> (cadastro só em outra empresa) ou <c>NotFound</c>.</param>
/// <param name="FullName">Nome do cadastro; nulo em <c>NotFound</c>.</param>
/// <param name="IsFavorite">Favorito da empresa.</param>
/// <param name="PreferredRoles">Funções de interesse na empresa.</param>
public sealed record CollaboratorLookupResponse(string Status, string? FullName, bool IsFavorite, IReadOnlyList<RoleOptionResponse> PreferredRoles);

/// <summary>
/// Busca global por CPF completo, só para incluir alguém no evento: de quem tem cadastro em outra empresa revela apenas o nome, nunca a
/// empresa nem os dados de contato.
/// </summary>
public sealed class LookupCollaboratorQueryHandler(AppDbContext dbContext, ILogger<LookupCollaboratorQueryHandler> logger)
{
    /// <summary>Retorna a situação do CPF ou 400 se inválido.</summary>
    public async Task<Result<CollaboratorLookupResponse>> HandleAsync(LookupCollaboratorQuery query, CancellationToken cancellationToken)
    {
        var parsed = Cpf.Create(query.Cpf);
        if (!parsed.IsSuccess)
            return Result<CollaboratorLookupResponse>.Failure(parsed.ErrorMessage!, parsed.ErrorStatusCode);
        var cpf = parsed.Value;

        var roles = dbContext.StaffRoles.AsNoTracking();
        var inBase = await (
                from link in dbContext.TenantCollaborators.AsNoTracking()
                join c in dbContext.Collaborators.AsNoTracking() on link.CollaboratorId equals c.Id
                where c.Cpf == cpf
                select new
                {
                    c.FullName,
                    link.IsFavorite,
                    Roles = RoleOptionResponse.Ranked(
                        link.PreferredRoleId, roles.Where(r => r.Id == link.PreferredRoleId).Select(r => r.Name).FirstOrDefault(),
                        link.SecondRoleId, roles.Where(r => r.Id == link.SecondRoleId).Select(r => r.Name).FirstOrDefault(),
                        link.ThirdRoleId, roles.Where(r => r.Id == link.ThirdRoleId).Select(r => r.Name).FirstOrDefault()),
                })
            .SingleOrDefaultAsync(cancellationToken);
        if (inBase is not null)
            return Found("InBase", inBase.FullName, inBase.IsFavorite, inBase.Roles);

        var global = await dbContext.Collaborators.AsNoTracking().Where(c => c.Cpf == cpf).Select(c => c.FullName).SingleOrDefaultAsync(cancellationToken);
        if (global is not null)
        {
            logger.LogInformation("Consulta global de CPF encontrou cadastro de outra empresa");
            return Found("Registered", global, false, []);
        }

        var pending = await dbContext.PendingCollaborators.AsNoTracking().Where(p => p.Cpf == cpf).Select(p => p.FullName).SingleOrDefaultAsync(cancellationToken);
        return pending is null ? Found("NotFound", null, false, []) : Found("Pending", pending, false, []);
    }

    private static Result<CollaboratorLookupResponse> Found(string status, string? name, bool favorite, IReadOnlyList<RoleOptionResponse> roles) =>
        Result<CollaboratorLookupResponse>.Success(new CollaboratorLookupResponse(status, name, favorite, roles));
}
