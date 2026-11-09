using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GestaoColaboradores.Api.Infrastructure.Http;

/// <summary>
/// Ponto único de registro de falhas técnicas: loga a exceção uma vez e devolve ProblemDetails sem detalhes internos.
/// </summary>
internal sealed class UnhandledExceptionHandler(IProblemDetailsService problemDetails, ILogger<UnhandledExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Requisição cancelada pelo cliente");
            httpContext.Response.StatusCode = 499;
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning("Entrada rejeitada durante o binding HTTP: {Reason}", badRequest.Message);
            return await WriteAsync(httpContext, exception, badRequest.StatusCode, "Entrada incompatível com o contrato.");
        }

        logger.LogError(exception, "Falha inesperada ao processar {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        return await WriteAsync(httpContext, exception, StatusCodes.Status500InternalServerError, "Não foi possível concluir a operação.");
    }

    private ValueTask<bool> WriteAsync(HttpContext httpContext, Exception exception, int status, string detail)
    {
        httpContext.Response.StatusCode = status;
        return problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Detail = detail }
        });
    }
}
