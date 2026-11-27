using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.GetPublicSignUpLink;

/// <summary>Situação pública do link de cadastro.</summary>
public enum PublicSignUpLinkStatus
{
    /// <summary>Aceita cadastros.</summary>
    Open,

    /// <summary>O prazo terminou; a coordenação precisa renovar ou gerar outro.</summary>
    Expired,
}

/// <summary>Dados públicos do link de cadastro.</summary>
/// <param name="TenantName">Nome da empresa, para o título e o texto do aceite.</param>
/// <param name="Status"><c>Open</c> ou <c>Expired</c>.</param>
public sealed record PublicSignUpLinkResponse(string TenantName, string Status);

/// <summary>Empresa e situação do link resolvido pelo código da rota (o filtro de tenancy já respondeu 404 se não existir).</summary>
public sealed class GetPublicSignUpLinkQueryHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock)
{
    /// <summary>Consulta a empresa e o prazo do link.</summary>
    public async Task<Result<PublicSignUpLinkResponse>> HandleAsync(string code, CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.RequireTenantId();
        var name = await dbContext.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.Name).SingleAsync(cancellationToken);
        var expiresAt = await dbContext.SignUpLinks.AsNoTracking().Where(l => l.Code == code).Select(l => l.ExpiresAt).SingleAsync(cancellationToken);
        var status = clock.GetUtcNow() >= expiresAt ? PublicSignUpLinkStatus.Expired : PublicSignUpLinkStatus.Open;
        return Result<PublicSignUpLinkResponse>.Success(new PublicSignUpLinkResponse(name, status.ToString()));
    }
}
