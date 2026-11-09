namespace GestaoColaboradores.Api.Infrastructure.Endpoints;

/// <summary>Índice único de rotas: delega aos <c>{Domain}EndpointRegistration</c> dos slices, sem rotas próprias.</summary>
internal static class EndpointRouteBuilderExtensions
{
    internal static IEndpointRouteBuilder MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");
        // Registrar aqui os domínios conforme forem criados, ex.: v1.MapEmployeesEndpoints();
        _ = v1;
        return app;
    }
}
