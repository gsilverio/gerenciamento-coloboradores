namespace GestaoColaboradores.Api.Common.Results;

/// <summary>
/// Resultado de uma operação: valor em caso de sucesso ou mensagem e código HTTP em caso de falha esperada.
/// Sucesso e falha são mutuamente exclusivos.
/// </summary>
/// <typeparam name="T">Tipo do valor retornado em caso de sucesso.</typeparam>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(bool isSuccess, T? value, string? errorMessage, int errorStatusCode)
    {
        IsSuccess = isSuccess;
        _value = value;
        ErrorMessage = errorMessage;
        ErrorStatusCode = errorStatusCode;
    }

    /// <summary>Indica se a operação foi bem-sucedida.</summary>
    public bool IsSuccess { get; }

    /// <summary>Valor do sucesso. Lança <see cref="InvalidOperationException"/> quando a operação falhou.</summary>
    public T Value =>
        IsSuccess
            ? _value!
            : throw new InvalidOperationException("Não é possível acessar Value quando IsSuccess é false.");

    /// <summary>Mensagem pública da falha (detail do ProblemDetails); nula em caso de sucesso.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Código HTTP sugerido para a falha (ex.: 400, 404, 409).</summary>
    public int ErrorStatusCode { get; }

    /// <summary>Cria um resultado de sucesso.</summary>
    /// <param name="value">Valor de retorno.</param>
    public static Result<T> Success(T value) => new(true, value, null, 200);

    /// <summary>Cria um resultado de falha esperada.</summary>
    /// <param name="errorMessage">Detalhe do problema em pt-BR, sem dados internos ou pessoais.</param>
    /// <param name="statusCode">Código HTTP da falha (4xx).</param>
    public static Result<T> Failure(string errorMessage, int statusCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
        ArgumentOutOfRangeException.ThrowIfLessThan(statusCode, 400);
        return new(false, default, errorMessage, statusCode);
    }

    /// <summary>Executa o ramo correspondente ao sucesso ou à falha.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<string, int, TOut> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(ErrorMessage!, ErrorStatusCode);
}
