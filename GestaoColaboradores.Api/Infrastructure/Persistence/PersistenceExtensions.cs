using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Registro do EF Core/Npgsql e aplicação de migrations na inicialização.</summary>
internal static class PersistenceExtensions
{
    internal static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PersistenceOptions>()
            .Bind(configuration.GetSection("Persistence"))
            .Validate(options => IsValidConnectionString(options.ConnectionString),
                "Configure Persistence:ConnectionString (appsettings.Development.json local ou Persistence__ConnectionString).")
            .ValidateOnStart();

        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IOptions<PersistenceOptions>>().Value.ConnectionString, PostgresEnums.Configure));

        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("postgresql", tags: ["ready"]);
        return services;
    }

    /// <summary>Aplica migrations pendentes; falha impede a inicialização da API.</summary>
    internal static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        app.Logger.LogInformation("Aplicando migrations pendentes do banco");
        await dbContext.Database.MigrateAsync(app.Lifetime.ApplicationStopping);
        app.Logger.LogInformation("Esquema do banco atualizado");
    }

    private static bool IsValidConnectionString(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(value);
            return !string.IsNullOrWhiteSpace(builder.Host) && !string.IsNullOrWhiteSpace(builder.Database);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
