using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(Event.NameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Event.NameMaxLength).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(Event.LocationMaxLength);
        builder.Property(x => x.RegistrationCode).HasMaxLength(Event.RegistrationCodeLength).IsFixedLength();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.Date });
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName });
        // Único no sistema: o link público não traz a empresa, que é resolvida pelo código.
        builder.HasIndex(x => x.RegistrationCode).IsUnique();
    }
}
