using GestaoColaboradores.Api.Common.Results;

namespace GestaoColaboradores.Api.Infrastructure.Http;

/// <summary>Converte <see cref="Result{T}"/> em respostas HTTP; falhas viram ProblemDetails (RFC 9457).</summary>
public static class ResultHttpExtensions
{
    /// <summary>Sucesso → 200 com corpo JSON.</summary>
    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.Match<IResult>(value => TypedResults.Ok(value), Problem);

    /// <summary>Sucesso → 201 Created com <c>Location</c> calculado a partir do valor.</summary>
    public static IResult ToCreatedHttpResult<T>(this Result<T> result, Func<T, string> location) =>
        result.Match<IResult>(value => TypedResults.Created(location(value), value), Problem);

    /// <summary>Sucesso → 201 Created sem <c>Location</c>, para recursos que não têm rota de consulta.</summary>
    public static IResult ToCreatedHttpResult<T>(this Result<T> result) =>
        result.Match<IResult>(value => TypedResults.Created((string?)null, value), Problem);

    /// <summary>Sucesso → 204 No Content.</summary>
    public static IResult ToNoContentHttpResult(this Result<Unit> result) =>
        result.Match<IResult>(_ => TypedResults.NoContent(), Problem);

    /// <summary>Sucesso → arquivo para download.</summary>
    public static IResult ToFileHttpResult(this Result<FileDownload> result) =>
        result.Match<IResult>(file => TypedResults.File(file.Content, file.ContentType, file.FileName), Problem);

    private static IResult Problem(string errorMessage, int statusCode) =>
        TypedResults.Problem(detail: errorMessage, statusCode: statusCode);
}

/// <summary>Arquivo gerado para download.</summary>
/// <param name="Content">Conteúdo.</param>
/// <param name="ContentType">Tipo MIME.</param>
/// <param name="FileName">Nome sugerido para salvar.</param>
public sealed record FileDownload(byte[] Content, string ContentType, string FileName);
