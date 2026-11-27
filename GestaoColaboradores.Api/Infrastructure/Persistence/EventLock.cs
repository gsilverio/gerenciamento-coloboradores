using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Serializa, por evento, operações que leem e ocupam vagas.</summary>
public static class EventLock
{
    /// <summary>Trava o evento até o fim da transação aberta (trava consultiva do PostgreSQL; não bloqueia as demais edições).</summary>
    public static async Task LockEventAsync(this AppDbContext dbContext, Guid eventId, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A trava do evento exige transação aberta.");
        var key = BitConverter.ToInt64(eventId.ToByteArray(), 8);
        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
    }
}
