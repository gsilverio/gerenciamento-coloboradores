namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Configuração da seção <c>Persistence</c>.</summary>
public sealed class PersistenceOptions
{
    /// <summary>
    /// Connection string SQLite. <c>Data Source</c> relativo é resolvido a partir do content root da API.
    /// </summary>
    public string ConnectionString { get; init; } = string.Empty;
}
