using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class EventStaffMemberConfiguration : IEntityTypeConfiguration<EventStaffMember>
{
    public void Configure(EntityTypeBuilder<EventStaffMember> builder)
    {
        builder.ToTable("event_staff_members");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FullName).HasMaxLength(EventStaffMember.FullNameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(EventStaffMember.FullNameMaxLength).IsRequired();
        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf.Value, value => Cpf.FromPersisted(value))
            .HasMaxLength(Cpf.Length)
            .IsFixedLength()
            .IsRequired();
        builder.Property(x => x.Room).HasMaxLength(EventStaffMember.RoomMaxLength);
        builder.Property(x => x.NormalizedRoom).HasMaxLength(EventStaffMember.RoomMaxLength);
        builder.Property(x => x.Attendance).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(EventStaffMember.NotesMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();

        // Sem cascata: evento só é excluído vazio; função só é excluída sem alocações.
        builder.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.EventId, x.Cpf }).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.EventId, x.NormalizedName });
        builder.HasIndex(x => new { x.TenantId, x.EventId, x.NormalizedRoom });
        builder.HasOne<Collaborator>().WithMany().HasForeignKey(x => x.CollaboratorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.RoleId);
        builder.HasIndex(x => x.CollaboratorId);
    }
}
