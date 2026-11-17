using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Users.CreateUser;

/// <summary>Rota de provisionamento de usuário.</summary>
public static class CreateUserEndpoints
{
    /// <summary>POST /api/v1/users.</summary>
    public static RouteGroupBuilder MapCreateUserEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/users", async (CreateUserRequest request, CreateUserCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreatedHttpResult())
            .AllowAnonymous()
            .AllowWithoutTenant()
            .AllowPendingPasswordChange()
            .AddEndpointFilter<ProvisioningKeyFilter>()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("CreateUser")
            .WithTags("Usuários")
            .WithSummary("Provisionar administrador da plataforma")
            .WithDescription($"Uso exclusivo do desenvolvedor: exige o header {ProvisioningKeyFilter.HeaderName} com a chave configurada em " +
                             "Provisioning:Key (no Swagger, botão Authorize → ProvisioningKey). Sem chave configurada, responde 404. " +
                             "Cria um administrador da plataforma (cria empresas e o primeiro Owner de cada uma), ativo e com troca de senha obrigatória " +
                             "no primeiro acesso. Não dá acesso a empresas; usuários de empresa são criados em /tenant/members.")
            .Produces<CreateUserResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
