using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.Shared;

/// <summary>Função oferecida no formulário público (apenas identificador e nome).</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome.</param>
public sealed record SignUpRoleResponse(Guid Id, string Name);

/// <summary>
/// Funções do catálogo do tenant ativo para os formulários públicos (link de cadastro e link de evento), sem descrição nem
/// contagens internas.
/// </summary>
public sealed class SignUpRolesReader(AppDbContext dbContext)
{
    /// <summary>Página em ordem alfabética.</summary>
    public Task<Page<SignUpRoleResponse>> ListAsync(PaginationRequest pagination, CancellationToken cancellationToken) =>
        dbContext.StaffRoles.AsNoTracking()
            .OrderBy(r => r.NormalizedName).ThenBy(r => r.Id)
            .Select(r => new SignUpRoleResponse(r.Id, r.Name))
            .ToPageAsync(pagination, cancellationToken);
}
