using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core único da aplicação, usado diretamente pelos handlers (sem repositórios).
/// Mapeamentos ficam em <c>Configurations/</c> e são aplicados pelo assembly.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>Catálogo de funções.</summary>
    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();

    /// <summary>Eventos.</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Colaboradores alocados nos eventos.</summary>
    public DbSet<EventStaffMember> EventStaffMembers => Set<EventStaffMember>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite não ordena/compara DateTimeOffset nativamente: grava como binário UTC.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}
