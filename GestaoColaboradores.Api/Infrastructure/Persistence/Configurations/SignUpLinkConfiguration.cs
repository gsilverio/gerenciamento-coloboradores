using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class SignUpLinkConfiguration : IEntityTypeConfiguration<SignUpLink>
{
    public void Configure(EntityTypeBuilder<SignUpLink> builder)
    {
        builder.ToTable("sign_up_links");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Code).HasMaxLength(SignUpLink.CodeLength).IsFixedLength().IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        // Um link por empresa; o código identifica a empresa nas rotas públicas.
        builder.HasIndex(x => x.TenantId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}
