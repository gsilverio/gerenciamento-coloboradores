using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(Tenant.NameMaxLength).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(Tenant.SlugMaxLength).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.Slug).IsUnique();

        // Único dado de tenancy semeado por migration (regra de arquitetura, seção 12).
        builder.HasData(new
        {
            DefaultTenant.Id,
            DefaultTenant.Name,
            DefaultTenant.Slug,
            IsActive = true,
            Version = DefaultTenant.Id,
            CreatedAt = DefaultTenant.SeededAt,
            UpdatedAt = DefaultTenant.SeededAt,
        });
    }
}

internal sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
    public void Configure(EntityTypeBuilder<TenantMembership> builder)
    {
        builder.ToTable("tenant_memberships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Role).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}

internal sealed class TenantCollaboratorConfiguration : IEntityTypeConfiguration<TenantCollaborator>
{
    public void Configure(EntityTypeBuilder<TenantCollaborator> builder)
    {
        builder.ToTable("tenant_collaborators");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Source).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Collaborator>().WithMany().HasForeignKey(x => x.CollaboratorId).OnDelete(DeleteBehavior.Restrict);
        // Função de interesse é só preferência: excluir a função do catálogo apenas limpa a preferência.
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.PreferredRoleId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.SecondRoleId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.ThirdRoleId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.TenantId, x.CollaboratorId }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.PreferredRoleId });
        builder.HasIndex(x => x.CollaboratorId);
    }
}
