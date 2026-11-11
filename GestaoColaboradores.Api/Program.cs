using GestaoColaboradores.Api.Infrastructure.DependencyInjection;
using GestaoColaboradores.Api.Infrastructure.Endpoints;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Observability;
using GestaoColaboradores.Api.Infrastructure.OpenApi;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Security;
using Serilog;

var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Production;
Log.Logger = new LoggerConfiguration().ConfigureConsole(environmentName).CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddObservability(builder.Configuration, builder.Environment);
    builder.Services.AddHttpConventions(builder.Configuration);
    builder.Services.AddSecurity(builder.Configuration);
    builder.Services.AddApiDocumentation();
    builder.Services.AddPersistence(builder.Configuration, builder.Environment);
    builder.Services.AddAppIdentity(builder.Configuration, builder.Environment);
    builder.Services.AddApplication();

    var app = builder.Build();

    app.UseTrustedProxies();
    app.UseHttpConventions();
    app.UseSecurityHeaders();
    app.UseObservability();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapApiDocumentation();
    app.MapHealthEndpoints();
    app.MapAllEndpoints();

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
