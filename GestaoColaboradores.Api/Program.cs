using GestaoColaboradores.Api.Infrastructure.DependencyInjection;
using GestaoColaboradores.Api.Infrastructure.Endpoints;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Observability;
using GestaoColaboradores.Api.Infrastructure.OpenApi;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Persistence.SqliteImport;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Serilog;

var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Production;
Log.Logger = new LoggerConfiguration().ConfigureConsole(environmentName).CreateBootstrapLogger();

try
{
    // "import-sqlite <arquivo.db>": aplica as migrations, copia os dados do SQLite antigo e encerra (sem subir a API).
    var (sqliteImportSource, hostArgs) = SqliteImporter.ParseArgs(args);
    var builder = WebApplication.CreateBuilder(hostArgs);

    builder.Services.AddObservability(builder.Configuration, builder.Environment);
    builder.Services.AddHttpConventions(builder.Configuration);
    builder.Services.AddSecurity(builder.Configuration);
    builder.Services.AddApiDocumentation();
    builder.Services.AddTenancy();
    builder.Services.AddPersistence(builder.Configuration);
    builder.Services.AddAppIdentity(builder.Configuration, builder.Environment);
    builder.Services.AddApplication();

    var app = builder.Build();

    app.UseTrustedProxies();
    app.UseHttpConventions();
    app.UseSecurityHeaders();
    app.UseObservability();
    // Swagger UI e arquivos do frontend são middleware (não endpoints): vêm antes da autorização para ficarem públicos.
    app.MapApiDocumentation();
    app.UseSpaStaticFiles();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseTenantResolution();
    app.UseAuthorization();
    app.MapHealthEndpoints();
    app.MapAllEndpoints();
    app.MapSpaFallback();

    if (sqliteImportSource is not null)
    {
        // Copia no esquema equivalente ao do SQLite e só depois aplica as migrations seguintes (ex.: tenancy).
        await app.ApplyMigrationsAsync(SqliteImporter.TargetMigration);
        await app.ImportSqliteAsync(sqliteImportSource);
        await app.ApplyMigrationsAsync();
        return;
    }

    await app.ApplyMigrationsAsync();

    await app.RunAsync();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Falha na inicialização da aplicação");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Ponto de entrada acessível ao host dos testes de integração.</summary>
public partial class Program;
