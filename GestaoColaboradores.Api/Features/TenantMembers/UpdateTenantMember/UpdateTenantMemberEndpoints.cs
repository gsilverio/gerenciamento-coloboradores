using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.TenantMembers.UpdateTenantMember;

/// <summary>Rota de alteração de papel e situação de usuário da empresa ativa.</summary>
public static class UpdateTenantMemberEndpoints
{
    /// <summary>PUT /api/v1/tenant/members/{membershipId}.</summary>
    public static RouteGroupBuilder MapUpdateTenantMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/tenant/members/{membershipId:guid}", async (Guid membershipId, UpdateTenantMemberRequest request,
                    UpdateTenantMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(membershipId, request, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.TenantAdmin)
            .WithName("UpdateTenantMember")
            .WithTags("Usuários da empresa")
            .WithSummary("Alterar papel e situação de usuário da empresa")
            .WithDescription("Owner altera papel e situação de qualquer usuário da empresa ativa; Admin só ativa ou desativa usuários Member. " +
                             "Desativar retira o acesso só a esta empresa, a partir da requisição seguinte. A empresa precisa manter um Owner " +
                             "ativo (409). Exige a versão observada (expectedVersion); versão desatualizada retorna 409.")
            .Produces<TenantMemberResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
