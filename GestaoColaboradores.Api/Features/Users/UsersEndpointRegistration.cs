using GestaoColaboradores.Api.Features.Users.CreateUser;

namespace GestaoColaboradores.Api.Features.Users;

/// <summary>Delegação das rotas de usuários (sem rotas próprias).</summary>
public static class UsersEndpointRegistration
{
    /// <summary>Registra os slices de usuários.</summary>
    public static RouteGroupBuilder MapUsersEndpoints(this RouteGroupBuilder v1) => v1.MapCreateUserEndpoints();
}
