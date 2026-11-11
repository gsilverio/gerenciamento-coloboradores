using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>
/// Protege o provisionamento de usuários com a chave de <see cref="ProvisioningOptions"/>.
/// Sem chave configurada o endpoint não existe (404); chave ausente ou errada recebe 401 sem distinção.
/// A comparação é feita sobre hashes em tempo constante, sem revelar tamanho ou prefixo da chave.
/// </summary>
internal sealed class ProvisioningKeyFilter(IOptions<ProvisioningOptions> options, ILogger<ProvisioningKeyFilter> logger) : IEndpointFilter
{
    /// <summary>Header que transporta a chave.</summary>
    public const string HeaderName = "X-Provisioning-Key";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var configured = options.Value.Key;
        if (string.IsNullOrEmpty(configured))
            return ValueTask.FromResult<object?>(TypedResults.Problem(statusCode: StatusCodes.Status404NotFound));

        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (!Matches(provided, configured))
        {
            logger.LogWarning("Tentativa de provisionamento com chave inválida");
            return ValueTask.FromResult<object?>(TypedResults.Problem(detail: "Chave de provisionamento inválida.", statusCode: StatusCodes.Status401Unauthorized));
        }

        return next(context);
    }

    private static bool Matches(string provided, string configured) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)),
            SHA256.HashData(Encoding.UTF8.GetBytes(configured)));
}
