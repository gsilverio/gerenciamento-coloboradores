using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core único da aplicação, usado diretamente pelos handlers (sem repositórios).
/// Inclui as tabelas de usuários do Identity (sem papéis). Mapeamentos ficam em <c>Configurations/</c> e são aplicados pelo assembly.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    /// <summary>Catálogo de funções.</summary>
    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();

    /// <summary>Eventos.</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Colaboradores alocados nos eventos.</summary>
    public DbSet<EventStaffMember> EventStaffMembers => Set<EventStaffMember>();

    /// <summary>Base de colaboradores (autocadastro, sem vínculo com evento).</summary>
    public DbSet<Collaborator> Collaborators => Set<Collaborator>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // O modelo do Identity vem primeiro; as configurações locais renomeiam suas tabelas para snake_case.
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite não ordena/compara DateTimeOffset nativamente: grava como binário UTC.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}
