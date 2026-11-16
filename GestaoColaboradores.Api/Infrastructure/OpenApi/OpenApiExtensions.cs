using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.OpenApi;

namespace GestaoColaboradores.Api.Infrastructure.OpenApi;

/// <summary>
/// Documento OpenAPI v1 e Swagger UI em pt-BR, com os esquemas Bearer e ProvisioningKey no botão Authorize.
/// Documento e Swagger UI são públicos em todos os ambientes (desligáveis com <c>ApiDocumentation:Enabled=false</c>);
/// as rotas documentadas continuam exigindo autenticação. A autorização do Swagger não é persistida no navegador,
/// para o access token não ir parar no <c>localStorage</c> da origem da aplicação.
/// </summary>
internal static class OpenApiExtensions
{
    private const string BearerScheme = "Bearer";
    private const string ProvisioningScheme = "ProvisioningKey";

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
                    Description = "API para cadastro e gestão de colaboradores. Entre em POST /api/v1/auth/login e use o accessToken " +
                                  "em Authorize → Bearer. O provisionamento de usuários usa Authorize → ProvisioningKey."
                };
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                {
                    [BearerScheme] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        Description = "Access token devolvido pelo login (válido por poucos minutos)."
                    },
                    [ProvisioningScheme] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Header,
                        Name = ProvisioningKeyFilter.HeaderName,
                        Description = "Chave de provisionamento (Provisioning:Key). Usada apenas em POST /api/v1/users."
                    }
                };
                document.Security =
                [
                    new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [] },
                    new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(ProvisioningScheme, document)] = [] }
                ];
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer<EnumMemberNamesSchemaTransformer>();
        });
        return services;
    }

    internal static WebApplication MapApiDocumentation(this WebApplication app)
    {
        var enabled = app.Configuration.GetValue<bool?>("ApiDocumentation:Enabled") ?? true;
        if (!enabled)
            return app;

        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Gestão de Colaboradores — v1");
            options.DocumentTitle = "Gestão de Colaboradores — API";
        });
        return app;
    }
}
