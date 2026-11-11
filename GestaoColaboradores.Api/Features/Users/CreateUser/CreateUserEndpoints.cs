using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Security;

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
            .AllowPendingPasswordChange()
            .AddEndpointFilter<ProvisioningKeyFilter>()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("CreateUser")
            .WithTags("Usuários")
            .WithSummary("Provisionar usuário")
            .WithDescription($"Uso exclusivo do desenvolvedor: exige o header {ProvisioningKeyFilter.HeaderName} com a chave configurada em " +
                             "Provisioning:Key (no Swagger, botão Authorize → ProvisioningKey). Sem chave configurada, responde 404. " +
                             "O usuário nasce ativo e precisa trocar a senha inicial no primeiro acesso.")
            .Produces<CreateUserResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
