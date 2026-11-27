using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class PendingCollaboratorConfiguration : IEntityTypeConfiguration<PendingCollaborator>
{
    public void Configure(EntityTypeBuilder<PendingCollaborator> builder)
    {
        builder.ToTable("pending_collaborators");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FullName).HasMaxLength(Collaborator.FullNameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Collaborator.FullNameMaxLength).IsRequired();
        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf.Value, value => Cpf.FromPersisted(value))
            .HasMaxLength(Cpf.Length)
            .IsFixedLength()
            .IsRequired();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.Cpf }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName });
    }
}
