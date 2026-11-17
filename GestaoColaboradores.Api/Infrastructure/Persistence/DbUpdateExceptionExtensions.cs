using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Classificação de falhas de gravação dependentes do provedor.</summary>
public static class DbUpdateExceptionExtensions
{
    /// <summary>Indica violação de índice único ou chave primária (corrida entre a checagem do handler e a gravação).</summary>
    public static bool IsUniqueConstraintViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
