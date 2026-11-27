using System.Linq.Expressions;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Domain.Tutorials;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core único da aplicação, usado diretamente pelos handlers (sem repositórios).
/// Inclui as tabelas de usuários do Identity (sem papéis). Mapeamentos ficam em <c>Configurations/</c> e são aplicados pelo assembly.
/// Toda entidade <see cref="ITenantOwned"/> recebe o filtro global <see cref="TenantFilter"/>: só o tenant ativo
/// (<see cref="ITenantContext"/>) é lido; sem tenant ativo, nada é lido.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
    : IdentityUserContext<AppUser, Guid>(options)
{
    /// <summary>Nome do filtro global por tenant (para <c>IgnoreQueryFilters(["Tenant"])</c>, restrito à infraestrutura de tenancy e à plataforma).</summary>
    public const string TenantFilter = "Tenant";

    /// <summary>Tenants.</summary>
    public DbSet<Tenant> Tenants => Set<Tenant>();

    /// <summary>Vínculos de usuários com tenants.</summary>
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();

    /// <summary>Catálogo de funções (por tenant).</summary>
    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();

    /// <summary>Eventos (por tenant).</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Salas dos eventos (por tenant).</summary>
    public DbSet<EventRoom> EventRooms => Set<EventRoom>();

    /// <summary>Histórico das salas (por tenant), só inclusão.</summary>
    public DbSet<EventRoomHistoryEntry> EventRoomHistory => Set<EventRoomHistoryEntry>();

    /// <summary>Vagas por função das salas (por tenant); alteradas só pela sala.</summary>
    public DbSet<EventRoomPosition> EventRoomPositions => Set<EventRoomPosition>();

    /// <summary>Vagas dos eventos fora de salas (por tenant).</summary>
    public DbSet<EventPosition> EventPositions => Set<EventPosition>();

    /// <summary>Colaboradores alocados nos eventos (por tenant).</summary>
    public DbSet<EventStaffMember> EventStaffMembers => Set<EventStaffMember>();

    /// <summary>
    /// Base global de pessoas, **sem filtro de tenant**. Consultas de um tenant partem de <see cref="TenantCollaborators"/>;
    /// acesso direto só por CPF ou id já obtido pelo vínculo.
    /// </summary>
    public DbSet<Collaborator> Collaborators => Set<Collaborator>();

    /// <summary>Vínculos das pessoas da base com os tenants (por tenant).</summary>
    public DbSet<TenantCollaborator> TenantCollaborators => Set<TenantCollaborator>();

    /// <summary>Cadastros pendentes importados (por tenant).</summary>
    public DbSet<PendingCollaborator> PendingCollaborators => Set<PendingCollaborator>();

    /// <summary>Link do cadastro público na base (um por tenant).</summary>
    public DbSet<SignUpLink> SignUpLinks => Set<SignUpLink>();

    /// <summary>Tutoriais já vistos por usuário (global, como o usuário; sem filtro de tenant).</summary>
    public DbSet<UserTutorial> UserTutorials => Set<UserTutorial>();

    // Lido a cada consulta pelo filtro global (o EF parametriza membros do contexto).
    private Guid CurrentTenantId => tenantContext.TenantId ?? Guid.Empty;

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // O modelo do Identity vem primeiro; as configurações locais renomeiam suas tabelas para snake_case.
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(type => typeof(ITenantOwned).IsAssignableFrom(type.ClrType)))
        {
            var entity = Expression.Parameter(entityType.ClrType, "entity");
            var filter = Expression.Lambda(
                Expression.Equal(
                    Expression.Property(entity, nameof(ITenantOwned.TenantId)),
                    Expression.Property(Expression.Constant(this), nameof(CurrentTenantId))),
                entity);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(TenantFilter, filter);
        }
    }
}
