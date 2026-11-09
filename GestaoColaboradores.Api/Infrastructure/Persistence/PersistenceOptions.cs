namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Configuração da seção <c>Persistence</c>.</summary>
public sealed class PersistenceOptions
{
    /// <summary>Connection string do PostgreSQL. Fornecida por configuração local ou variável de ambiente, nunca versionada.</summary>
    public string ConnectionString { get; init; } = string.Empty;
}
