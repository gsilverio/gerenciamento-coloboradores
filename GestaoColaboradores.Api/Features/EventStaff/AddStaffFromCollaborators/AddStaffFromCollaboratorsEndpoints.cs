using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.AddStaffFromCollaborators;

/// <summary>Rota de vínculo de colaboradores da base ao evento.</summary>
public static class AddStaffFromCollaboratorsEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/staff/from-collaborators.</summary>
    public static RouteGroupBuilder MapAddStaffFromCollaboratorsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/staff/from-collaborators", async (Guid eventId, AddStaffFromCollaboratorsRequest request,
                    AddStaffFromCollaboratorsCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToHttpResult())
            .WithName("AddStaffFromCollaborators")
            .WithTags("Colaboradores do evento")
            .WithSummary("Vincular colaboradores da base ao evento")
            .WithDescription("Copia nome e CPF dos cadastros da base para novas alocações (presença Pending, sem sala), guardando a referência ao cadastro. " +
                             "A função é a informada ou, se vazia, a função de interesse de cada colaborador. Quem já está no evento (mesmo CPF) é ignorado.")
            .Produces<AddStaffFromCollaboratorsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
