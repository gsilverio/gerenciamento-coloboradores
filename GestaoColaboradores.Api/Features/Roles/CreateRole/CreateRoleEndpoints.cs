using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Roles.CreateRole;

/// <summary>Rota de cadastro de função.</summary>
public static class CreateRoleEndpoints
{
    /// <summary>POST /api/v1/roles.</summary>
    public static RouteGroupBuilder MapCreateRoleEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/roles", async (CreateRoleRequest request, CreateRoleCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreatedHttpResult(r => $"/api/v1/roles/{r.Id}"))
            .WithName("CreateRole")
            .WithTags("Funções")
            .WithSummary("Cadastrar função")
            .WithDescription("Cadastra uma função no catálogo global. O nome é único (sem diferenciar acentos/caixa).")
            .Produces<StaffRoleResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
