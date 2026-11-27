using GestaoColaboradores.Api.Infrastructure.Endpoints;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Security;

/// <summary>Limites por IP (seção <c>Security:RateLimiting</c>), por janela de 1 minuto.</summary>
public sealed class RateLimitingOptions
{
    /// <summary>Requisições por minuto em login, renovação, provisionamento e cadastro público.</summary>
    public int AuthPermitLimit { get; init; } = 10;

    /// <summary>
    /// Requisições por minuto na inscrição em evento: maior que a de autenticação porque um grupo pode abrir o link na mesma rede,
    /// e separada dela para não bloquear o login da coordenação.
    /// </summary>
    public int PublicRegistrationPermitLimit { get; init; } = 30;

    /// <summary>Requisições por minuto no restante da API.</summary>
    public int GlobalPermitLimit { get; init; } = 300;
}

/// <summary>Proxies cujo <c>X-Forwarded-For</c> é confiável (seção <c>Security</c>).</summary>
public sealed class TrustedProxyOptions
{
    /// <summary>IPs de proxies confiáveis (ex.: contêiner do túnel).</summary>
    public string[] KnownProxies { get; init; } = [];

    /// <summary>Redes confiáveis em notação CIDR (ex.: rede do Docker).</summary>
    public string[] KnownNetworks { get; init; } = [];
}

/// <summary>Rate limiting, proxies confiáveis e cabeçalhos de segurança.</summary>
internal static class SecurityExtensions
{
    /// <summary>Nome da política estrita das rotas de autenticação, provisionamento e cadastro público.</summary>
    internal const string AuthRateLimitPolicy = "auth";

    /// <summary>Nome da política das rotas públicas de inscrição em evento.</summary>
    internal const string PublicRegistrationRateLimitPolicy = "public-registration";

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private const string ApiContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>Espelha a política injetada pelo build do frontend (<c>vite.config.ts</c>); manter as duas iguais.</summary>
    private const string SpaContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self' https://viacep.com.br; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    internal static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection("Security:RateLimiting"))
            .Validate(o => o.AuthPermitLimit > 0 && o.PublicRegistrationPermitLimit > 0 && o.GlobalPermitLimit > 0, "Limites de Security:RateLimiting devem ser positivos.")
            .ValidateOnStart();

        services.AddOptions<TrustedProxyOptions>()
            .Bind(configuration.GetSection("Security"))
            .Validate(o => o.KnownProxies.All(p => IPAddress.TryParse(p, out _)), "Security:KnownProxies contém IP inválido.")
            .Validate(o => o.KnownNetworks.All(n => System.Net.IPNetwork.TryParse(n, out _)), "Security:KnownNetworks contém rede CIDR inválida.")
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<TrustedProxyOptions>>((forwarded, trusted) =>
            {
                forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var proxy in trusted.Value.KnownProxies)
                    forwarded.KnownProxies.Add(IPAddress.Parse(proxy));
                foreach (var network in trusted.Value.KnownNetworks)
                    forwarded.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            });

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, limits) =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.OnRejected = WriteRejectionAsync;
                limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    FixedWindowByIp(context, limits.Value.GlobalPermitLimit));
                limiter.AddPolicy(AuthRateLimitPolicy, context => FixedWindowByIp(context, limits.Value.AuthPermitLimit));
                limiter.AddPolicy(PublicRegistrationRateLimitPolicy, context => FixedWindowByIp(context, limits.Value.PublicRegistrationPermitLimit));
            });

        services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));
        return services;
    }

    /// <summary>Lê o IP real a partir de proxies confiáveis; deve vir antes de tudo que usa o IP.</summary>
    internal static WebApplication UseTrustedProxies(this WebApplication app)
    {
        app.UseForwardedHeaders();
        return app;
    }

    /// <summary>Cabeçalhos de segurança em todas as respostas e HSTS fora de Development.</summary>
    internal static WebApplication UseSecurityHeaders(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            app.UseHsts();

        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                // A Swagger UI precisa carregar scripts e estilos próprios; as respostas da API não carregam nada;
                // as páginas do frontend recebem a mesma política do build (mais frame-ancestors, que só vale por cabeçalho).
                if (!context.Request.Path.StartsWithSegments("/swagger"))
                    headers.ContentSecurityPolicy = SpaHostingExtensions.IsBackendPath(context.Request.Path)
                        ? ApiContentSecurityPolicy
                        : SpaContentSecurityPolicy;
                // Toda resposta da API pode trazer dado pessoal (CPF da equipe, e-mails, base de colaboradores) ou de sessão:
                // nenhuma fica em cache do navegador ou de intermediários.
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    headers.CacheControl = "no-store";
                    headers.Pragma = "no-cache";
                }
                return Task.CompletedTask;
            });
            return next(context);
        });
        return app;
    }

    private static RateLimitPartition<string> FixedWindowByIp(HttpContext context, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = Window, QueueLimit = 0 });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GestaoColaboradores.Api.RateLimiting");
        logger.LogWarning("Limite de requisições excedido em {Path}", http.Request.Path);

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Detail = "Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente."
            }
        });
    }
}
