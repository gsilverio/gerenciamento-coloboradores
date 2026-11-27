using GestaoColaboradores.Api.Infrastructure.Persistence.SqliteImport;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Registro do EF Core (PostgreSQL) e aplicação de migrations na inicialização.</summary>
internal static class PersistenceExtensions
{
    internal static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PersistenceOptions>()
            .Bind(configuration.GetSection("Persistence"))
            .Validate(options => IsValidConnectionString(options.ConnectionString),
                "Configure Persistence:ConnectionString com uma connection string PostgreSQL (ex.: Host=localhost;Database=gestao_colaboradores;Username=...;Password=...).")
            .ValidateOnStart();

        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseAppPostgres(provider.GetRequiredService<IOptions<PersistenceOptions>>().Value.ConnectionString)
            .AddInterceptors(
                new RoomHistoryRecorder(provider.GetRequiredService<IHttpContextAccessor>(), provider.GetRequiredService<TimeProvider>()),
                new TenantWriteGuard(provider.GetRequiredService<ITenantContext>())));

        services.AddHttpContextAccessor();

        services.AddScoped<SqliteImporter>();
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("database", tags: ["ready"]);
        return services;
    }

    /// <summary>Configura o provedor PostgreSQL com os mapeamentos da aplicação (enums nativos).</summary>
    internal static DbContextOptionsBuilder UseAppPostgres(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, PostgresEnums.Map);

    /// <summary>
    /// Aplica migrations pendentes; falha impede a inicialização da API. Com <paramref name="targetMigration"/>, para nela
    /// (usado pela importação do SQLite) e recusa bancos que já passaram dela: voltar migrations apagaria dados.
    /// </summary>
    internal static async Task ApplyMigrationsAsync(this WebApplication app, string? targetMigration = null)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (targetMigration is not null)
        {
            var applied = await dbContext.Database.GetAppliedMigrationsAsync(app.Lifetime.ApplicationStopping);
            if (applied.Any(migration => string.CompareOrdinal(migration, targetMigration) > 0))
                throw new InvalidOperationException($"O banco já está além de {targetMigration}; a importação só roda em banco novo.");
        }

        app.Logger.LogInformation("Aplicando migrations pendentes do banco");
        await dbContext.Database.MigrateAsync(targetMigration, app.Lifetime.ApplicationStopping);
        app.Logger.LogInformation("Esquema do banco atualizado");
    }

    /// <summary>Executa a importação única do banco SQLite antigo (ver <see cref="SqliteImporter"/>).</summary>
    internal static async Task ImportSqliteAsync(this WebApplication app, string sourcePath)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SqliteImporter>().ImportAsync(sourcePath, app.Lifetime.ApplicationStopping);
    }

    /// <summary>Aceita apenas connection strings PostgreSQL com host e banco informados.</summary>
    internal static bool IsValidConnectionString(string? value)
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
