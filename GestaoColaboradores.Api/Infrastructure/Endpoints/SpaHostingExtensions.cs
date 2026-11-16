using Microsoft.Net.Http.Headers;

namespace GestaoColaboradores.Api.Infrastructure.Endpoints;

/// <summary>
/// Publica o build do frontend (<c>wwwroot/</c>, copiado na imagem Docker) na mesma origem da API.
/// Só é ativado quando <c>wwwroot/index.html</c> existe; em desenvolvimento o frontend continua no Vite.
/// Arquivos estáticos e as rotas do SPA são públicos: a proteção está nas rotas da API.
/// </summary>
internal static class SpaHostingExtensions
{
    /// <summary>Prefixos atendidos pelo backend; nunca recebem o <c>index.html</c> (404 continua ProblemDetails).</summary>
    private static readonly string[] BackendPrefixes = ["/api", "/openapi", "/swagger", "/health"];

    /// <summary>Indica se há build do frontend para servir.</summary>
    internal static bool HasSpa(this IWebHostEnvironment environment) =>
        environment.WebRootFileProvider.GetFileInfo("index.html").Exists;

    /// <summary>Caminho pertencente ao backend (API, documentação e saúde).</summary>
    internal static bool IsBackendPath(PathString path) => BackendPrefixes.Any(prefix => path.StartsWithSegments(prefix));

    /// <summary>Arquivos estáticos antes da autenticação; assets com hash ficam em cache longo, o restante revalida.</summary>
    internal static WebApplication UseSpaStaticFiles(this WebApplication app)
    {
        if (!app.Environment.HasSpa())
            return app;

        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context => context.Context.Response.Headers[HeaderNames.CacheControl] =
                context.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache"
        });
        return app;
    }

    /// <summary>
    /// Rotas do SPA (ex.: <c>/events/123</c>) recebem o <c>index.html</c> e o React Router resolve no navegador.
    /// Caminhos do backend sem rota correspondente continuam 404 em ProblemDetails.
    /// </summary>
    internal static WebApplication MapSpaFallback(this WebApplication app)
    {
        if (!app.Environment.HasSpa())
            return app;

        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
        app.MapFallback(async context =>
            {
                if (IsBackendPath(context.Request.Path) || !HttpMethods.IsGet(context.Request.Method))
                {
                    await TypedResults.Problem(statusCode: StatusCodes.Status404NotFound).ExecuteAsync(context);
                    return;
                }

                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
                await context.Response.SendFileAsync(index, context.RequestAborted);
            })
            .AllowAnonymous()
            .ExcludeFromDescription();
        return app;
    }
}
