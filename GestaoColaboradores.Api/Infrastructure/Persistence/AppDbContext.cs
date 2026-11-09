using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core único da aplicação, usado diretamente pelos handlers (sem repositórios).
/// Mapeamentos ficam em <c>Configurations/</c> e são aplicados pelo assembly.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
