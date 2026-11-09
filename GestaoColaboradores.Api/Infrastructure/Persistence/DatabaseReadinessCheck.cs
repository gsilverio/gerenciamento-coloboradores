using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Readiness: verifica se o PostgreSQL aceita conexões. Não expõe detalhes na resposta pública.</summary>
internal sealed class DatabaseReadinessCheck(AppDbContext dbContext, ILogger<DatabaseReadinessCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Database.CanConnectAsync(cancellationToken))
            return HealthCheckResult.Healthy();

        logger.LogWarning("PostgreSQL indisponível na verificação de prontidão");
        return HealthCheckResult.Unhealthy();
    }
}
