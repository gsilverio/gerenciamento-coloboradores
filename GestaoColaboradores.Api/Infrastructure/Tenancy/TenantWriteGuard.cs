using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>
/// Recusa gravar entidade <see cref="ITenantOwned"/> de tenant diferente do ativo (ou sem tenant ativo).
/// O filtro global já impede ler dados de outro tenant; esta guarda pega o bug de criar ou alterar um registro
/// com o tenant errado. Falha aqui é exceção (bug), não regra de negócio.
/// </summary>
internal sealed class TenantWriteGuard(ITenantContext tenantContext) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        EnsureSameTenant(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        EnsureSameTenant(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void EnsureSameTenant(DbContext? context)
    {
        if (context is null)
            return;
        foreach (var entry in context.ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;
            if (!tenantContext.CanWrite(entry.Entity.TenantId))
                throw new InvalidOperationException(
                    $"Gravação de {entry.Metadata.ClrType.Name} fora do tenant ativo bloqueada.");
        }
    }
}
