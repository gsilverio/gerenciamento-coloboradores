using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Registro do EF Core (SQLite) e aplicação de migrations na inicialização.</summary>
internal static class PersistenceExtensions
{
    internal static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<PersistenceOptions>()
            .Bind(configuration.GetSection("Persistence"))
            .Validate(options => TryResolveConnectionString(options.ConnectionString, environment.ContentRootPath, out _),
                "Configure Persistence:ConnectionString com um Data Source SQLite (ex.: Data Source=App_Data/gestao-colaboradores.db).")
            .ValidateOnStart();

        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var configured = provider.GetRequiredService<IOptions<PersistenceOptions>>().Value.ConnectionString;
            TryResolveConnectionString(configured, environment.ContentRootPath, out var connectionString);
            options.UseSqlite(connectionString);
        });

        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("database", tags: ["ready"]);
        return services;
    }

    /// <summary>Aplica migrations pendentes; falha impede a inicialização da API.</summary>
    internal static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        EnsureDatabaseDirectory(dbContext.Database.GetConnectionString());
        app.Logger.LogInformation("Aplicando migrations pendentes do banco");
        await dbContext.Database.MigrateAsync(app.Lifetime.ApplicationStopping);
        app.Logger.LogInformation("Esquema do banco atualizado");
    }

    /// <summary>Resolve um Data Source relativo a partir do content root (independente do diretório de execução).</summary>
    internal static bool TryResolveConnectionString(string? value, string contentRoot, out string connectionString)
    {
        connectionString = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            return false;
        try
        {
            var builder = new SqliteConnectionStringBuilder(value);
            if (string.IsNullOrWhiteSpace(builder.DataSource))
                return false;
            if (builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
                builder.DataSource = Path.GetFullPath(Path.Combine(contentRoot, builder.DataSource));
            connectionString = builder.ToString();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static void EnsureDatabaseDirectory(string? connectionString)
    {
        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        var directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }
}
