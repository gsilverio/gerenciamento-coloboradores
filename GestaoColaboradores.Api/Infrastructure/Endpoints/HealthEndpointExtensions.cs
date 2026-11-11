using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GestaoColaboradores.Api.Infrastructure.Endpoints;

/// <summary>Endpoints técnicos de saúde: liveness não depende do banco; readiness verifica o banco; ambos sem autenticação.</summary>
internal static class HealthEndpointExtensions
{
    internal static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteAsync })
            .WithName("Liveness").WithSummary("Verificar se o processo está ativo").WithTags("Operação").AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready"), ResponseWriter = WriteAsync })
            .WithName("Readiness").WithSummary("Verificar disponibilidade do banco").WithTags("Operação").AllowAnonymous();
        return app;
    }

    private static Task WriteAsync(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() }, context.RequestAborted);
}
