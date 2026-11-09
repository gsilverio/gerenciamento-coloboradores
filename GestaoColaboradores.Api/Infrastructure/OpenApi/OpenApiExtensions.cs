using Microsoft.OpenApi;

namespace GestaoColaboradores.Api.Infrastructure.OpenApi;

/// <summary>Documento OpenAPI v1 e Swagger UI em pt-BR.</summary>
internal static class OpenApiExtensions
{
    internal static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Gestão de Colaboradores — API",
                    Version = "v1",
                    Description = "API para cadastro e gestão de colaboradores."
                };
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer<EnumMemberNamesSchemaTransformer>();
        });
        return services;
    }

    internal static WebApplication MapApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Gestão de Colaboradores — v1");
            options.DocumentTitle = "Gestão de Colaboradores — API";
        });
        return app;
    }
}
