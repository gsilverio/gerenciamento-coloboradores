using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Factory usada apenas pelo EF CLI; lê a mesma configuração do host (appsettings + ambiente + variáveis).</summary>
internal sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var directory = Directory.GetCurrentDirectory();
        var projectDirectory = File.Exists(Path.Combine(directory, "appsettings.json"))
            ? directory
            : Path.Combine(directory, "GestaoColaboradores.Api");
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environments.Development;
        var configuration = new ConfigurationBuilder()
            .SetBasePath(projectDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration["Persistence:ConnectionString"];
        if (!PersistenceExtensions.IsValidConnectionString(connectionString))
            throw new InvalidOperationException("Configure Persistence:ConnectionString ou Persistence__ConnectionString para executar o EF CLI.");

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppPostgres(connectionString!);
        // Sem tenant: o EF CLI só lê o modelo e aplica migrations.
        return new AppDbContext(options.Options, new TenantContext());
    }
}
