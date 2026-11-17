using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.TenantMembers.AddTenantMember;

/// <summary>Rota de inclusão de usuário na empresa ativa.</summary>
public static class AddTenantMemberEndpoints
{
    /// <summary>POST /api/v1/tenant/members.</summary>
    public static RouteGroupBuilder MapAddTenantMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/tenant/members", async (AddTenantMemberRequest request, AddTenantMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreatedHttpResult(_ => "/api/v1/tenant/members"))
            .RequireAuthorization(TenancyPolicies.TenantAdmin)
            .WithName("AddTenantMember")
            .WithTags("Usuários da empresa")
            .WithSummary("Incluir usuário na empresa")
            .WithDescription("Inclui um usuário na empresa ativa (Owner ou Admin). Owner inclui qualquer papel; Admin inclui apenas Member. " +
                             "E-mail novo cria o usuário com a senha inicial informada e troca obrigatória no primeiro acesso; e-mail que já " +
                             "acessa outra empresa só ganha o vínculo e continua com a senha que já usa. Usuário já na empresa responde 409.")
            .Produces<AddedTenantMemberResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
