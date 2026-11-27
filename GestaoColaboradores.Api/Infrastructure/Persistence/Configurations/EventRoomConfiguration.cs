using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class EventRoomConfiguration : IEntityTypeConfiguration<EventRoom>
{
    public void Configure(EntityTypeBuilder<EventRoom> builder)
    {
        builder.ToTable("event_rooms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Number).HasMaxLength(EventStaffMember.RoomMaxLength).IsRequired();
        builder.Property(x => x.NormalizedNumber).HasMaxLength(EventStaffMember.RoomMaxLength).IsRequired();
        builder.Property(x => x.Block).HasMaxLength(EventRoom.PlaceMaxLength);
        builder.Property(x => x.Floor).HasMaxLength(EventRoom.PlaceMaxLength);
        builder.Property(x => x.Notes).HasMaxLength(EventRoom.NotesMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.EventId, x.NormalizedNumber }).IsUnique();
        // As vagas são parte da sala (sem histórico próprio): saem junto com ela.
        builder.HasMany(x => x.Positions).WithOne().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Positions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EventRoomPositionConfiguration : IEntityTypeConfiguration<EventRoomPosition>
{
    public void Configure(EntityTypeBuilder<EventRoomPosition> builder)
    {
        builder.ToTable("event_room_positions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.RoomId, x.RoleId }).IsUnique();
    }
}
