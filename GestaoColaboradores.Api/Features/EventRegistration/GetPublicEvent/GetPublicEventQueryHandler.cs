using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.GetPublicEvent;

/// <summary>Dados públicos do evento do link.</summary>
/// <param name="TenantName">Nome da empresa.</param>
/// <param name="TenantSlug">Slug da empresa.</param>
/// <param name="EventName">Nome do evento.</param>
/// <param name="Date">Data (YYYY-MM-DD).</param>
/// <param name="Location">Local.</param>
/// <param name="Status"><c>Open</c>, <c>Expired</c> ou <c>Closed</c>.</param>
public sealed record PublicEventResponse(string TenantName, string TenantSlug, string EventName, DateOnly Date, string? Location, string Status);

/// <summary>Consulta o evento do link de inscrição, sem totais nem dados da equipe.</summary>
public sealed class GetPublicEventQueryHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock)
{
    /// <summary>Retorna o evento ou 404.</summary>
    public async Task<Result<PublicEventResponse>> HandleAsync(string code, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.AsNoTracking().SingleOrDefaultAsync(e => e.RegistrationCode == code, cancellationToken);
        if (entity is null)
            return Result<PublicEventResponse>.Failure(EventRegistrar.LinkNotFound, 404);

        var tenantId = tenantContext.RequireTenantId();
        var tenant = await dbContext.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new { t.Name, t.Slug })
            .SingleAsync(cancellationToken);
        return Result<PublicEventResponse>.Success(new PublicEventResponse(
            tenant.Name, tenant.Slug, entity.Name, entity.Date, entity.Location, EventRegistrar.StatusAt(entity, clock.GetUtcNow()).ToString()));
    }
}
