using GestaoColaboradores.Api.Common.Results;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Marca rotas permitidas enquanto a troca da senha inicial está pendente.</summary>
public sealed class AllowPendingPasswordChangeAttribute : Attribute;

/// <summary>
/// Bloqueia no servidor (403) toda rota não marcada com <see cref="AllowPendingPasswordChangeAttribute"/>
/// para quem ainda usa a senha inicial definida pelo desenvolvedor.
/// </summary>
internal sealed class PasswordChangeRequiredFilter : IEndpointFilter
{
    internal const string Message = "Defina uma nova senha antes de continuar.";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var pending = http.User.HasClaim(AppClaimTypes.MustChangePassword, "true");
        if (pending && http.GetEndpoint()?.Metadata.GetMetadata<AllowPendingPasswordChangeAttribute>() is null)
            return ValueTask.FromResult<object?>(TypedResults.Problem(detail: Message, statusCode: StatusCodes.Status403Forbidden));
        return next(context);
    }
}

/// <summary>Atalhos de metadados de autenticação para os endpoints.</summary>
public static class AuthEndpointConventions
{
    /// <summary>Permite a rota enquanto a troca de senha está pendente.</summary>
    public static TBuilder AllowPendingPasswordChange<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new AllowPendingPasswordChangeAttribute());
}

/// <summary>Converte erros do Identity (já em pt-BR) em falha de <see cref="Result{T}"/>.</summary>
public static class IdentityResultExtensions
{
    /// <summary>Junta as descrições em uma única mensagem.</summary>
    public static Result<T> ToFailure<T>(this Microsoft.AspNetCore.Identity.IdentityResult result, int statusCode = StatusCodes.Status400BadRequest) =>
        Result<T>.Failure(string.Join(" ", result.Errors.Select(e => e.Description).Distinct()), statusCode);
}
