using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.GetSignUpTenant;

/// <summary>Empresa dona do link do "Trabalhe Conosco" (dados públicos).</summary>
/// <param name="Name">Nome exibido no título e no texto do aceite.</param>
/// <param name="Slug">Identificador público.</param>
public sealed record SignUpTenantResponse(string Name, string Slug);

/// <summary>Devolve nome e slug da empresa resolvida pelo slug da rota (o filtro de tenancy já respondeu 404 se não existir).</summary>
public sealed class GetSignUpTenantQueryHandler(AppDbContext dbContext, ITenantContext tenantContext)
{
    /// <summary>Consulta a empresa do contexto.</summary>
    public async Task<Result<SignUpTenantResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.RequireTenantId();
        var tenant = await dbContext.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new SignUpTenantResponse(t.Name, t.Slug))
            .SingleAsync(cancellationToken);
        return Result<SignUpTenantResponse>.Success(tenant);
    }
}
