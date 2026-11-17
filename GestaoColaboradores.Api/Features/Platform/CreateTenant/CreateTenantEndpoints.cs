using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.CreateTenant;

/// <summary>Rota de criação de empresa.</summary>
public static class CreateTenantEndpoints
{
    /// <summary>POST /api/v1/platform/tenants.</summary>
    public static RouteGroupBuilder MapCreateTenantEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/platform/tenants", async (CreateTenantRequest request, CreateTenantCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreatedHttpResult(t => $"/api/v1/platform/tenants/{t.Id}"))
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("CreateTenant")
            .WithTags("Plataforma")
            .WithSummary("Criar empresa")
            .WithDescription("Exclusivo do administrador da plataforma. Cria a empresa com o catálogo inicial de funções e o primeiro Owner " +
                             "(e-mail novo recebe a senha inicial com troca obrigatória; e-mail existente só ganha o vínculo).")
            .Produces<PlatformTenantResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
