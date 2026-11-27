using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class EventRoomHistoryConfiguration : IEntityTypeConfiguration<EventRoomHistoryEntry>
{
    public void Configure(EntityTypeBuilder<EventRoomHistoryEntry> builder)
    {
        builder.ToTable("event_room_history");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RoomNumber).HasMaxLength(EventStaffMember.RoomMaxLength).IsRequired();
        builder.Property(x => x.ActorName).HasMaxLength(EventRoomHistoryEntry.TextMaxLength).IsRequired();
        builder.Property(x => x.Field).HasMaxLength(50);
        builder.Property(x => x.OldValue).HasMaxLength(EventRoomHistoryEntry.TextMaxLength);
        builder.Property(x => x.NewValue).HasMaxLength(EventRoomHistoryEntry.TextMaxLength);
        builder.Property(x => x.StaffName).HasMaxLength(EventRoomHistoryEntry.TextMaxLength);
        builder.Property(x => x.StaffCpf)
            .HasConversion(cpf => cpf == null ? null : cpf.Value, value => value == null ? null : Cpf.FromPersisted(value))
            .HasMaxLength(Cpf.Length)
            .IsFixedLength();
        // Sem chave para a sala: o histórico fica depois da exclusão dela. O evento só é excluído vazio, e leva o histórico junto.
        builder.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.RoomId, x.OccurredAt });
        builder.HasIndex(x => x.EventId);
    }
}
