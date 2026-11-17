namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Configuração da seção <c>Persistence</c>.</summary>
public sealed class PersistenceOptions
{
    /// <summary>Connection string PostgreSQL (segredo: fora do Git, via appsettings local ou variável de ambiente).</summary>
    public string ConnectionString { get; init; } = string.Empty;
}
