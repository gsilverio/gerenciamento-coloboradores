using System.Security.Claims;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.UpdatePlatformUser;

/// <summary>Rota de alteração de usuário pela plataforma.</summary>
public static class UpdatePlatformUserEndpoints
{
    /// <summary>PUT /api/v1/platform/users/{userId}.</summary>
    public static RouteGroupBuilder MapUpdatePlatformUserEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/platform/users/{userId:guid}", async (Guid userId, UpdatePlatformUserRequest request, ClaimsPrincipal principal,
                    UpdatePlatformUserCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(userId, request, principal, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("UpdatePlatformUser")
            .WithTags("Plataforma")
            .WithSummary("Alterar usuário")
            .WithDescription("Exclusivo do administrador da plataforma: nome, situação global (desativar bloqueia todas as empresas e encerra as " +
                             "sessões) e administração da plataforma. Recusa (409) deixar empresa ativa sem responsável ou a plataforma sem " +
                             "administrador; ninguém desativa nem rebaixa a si mesmo (400). Exige a versão observada (expectedVersion).")
            .Produces<PlatformUserResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
