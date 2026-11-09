using GestaoColaboradores.Api.Domain.Events;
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
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.Date);
        builder.HasIndex(x => x.NormalizedName);
    }
}
