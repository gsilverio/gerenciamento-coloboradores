namespace GestaoColaboradores.Api.Common.Results;

/// <summary>Tipo vazio para <see cref="Result{T}"/> em operações sem valor de retorno.</summary>
public readonly struct Unit
{
    /// <summary>Instância única de sucesso.</summary>
    public static Unit Value => default;
}
