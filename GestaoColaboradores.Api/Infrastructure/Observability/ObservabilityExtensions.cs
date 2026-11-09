using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Sinks.SystemConsole.Themes;

namespace GestaoColaboradores.Api.Infrastructure.Observability;

/// <summary>Serilog como provedor de logs: texto colorido em Development, JSON compacto nos demais ambientes.</summary>
internal static class ObservabilityExtensions
{
    private const string TextTemplate = "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    internal static LoggerConfiguration ConfigureConsole(this LoggerConfiguration logger, string environment)
    {
        logger.Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "GestaoColaboradores.Api")
            .Enrich.WithProperty("Environment", environment);

        return environment == Environments.Development
            ? logger.WriteTo.Console(outputTemplate: TextTemplate, theme: AnsiConsoleTheme.Literate)
            : logger.WriteTo.Console(new CompactJsonFormatter());
    }

    internal static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSerilog((provider, logger) => logger
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(provider)
            .ConfigureConsole(environment.EnvironmentName));
        return services;
    }

    internal static WebApplication UseObservability(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondeu {StatusCode} em {Elapsed:0.000} ms";
            options.GetLevel = (context, _, exception) =>
                exception is not null || context.Response.StatusCode >= 500 ? LogEventLevel.Error :
                context.Response.StatusCode >= 400 ? LogEventLevel.Warning :
                context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Debug :
                LogEventLevel.Information;
        });
        return app;
    }
}
