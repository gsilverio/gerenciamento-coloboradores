using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class CollaboratorConfiguration : IEntityTypeConfiguration<Collaborator>
{
    public void Configure(EntityTypeBuilder<Collaborator> builder)
    {
        builder.ToTable("collaborators");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FullName).HasMaxLength(Collaborator.FullNameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Collaborator.FullNameMaxLength).IsRequired();
        builder.Property(x => x.Cpf)
            .HasConversion(cpf => cpf.Value, value => Cpf.FromPersisted(value))
            .HasMaxLength(Cpf.Length)
            .IsFixedLength()
            .IsRequired();
        builder.Property(x => x.Phone)
            .HasConversion(phone => phone.Value, value => Phone.FromPersisted(value))
            .HasMaxLength(Phone.MaxLength)
            .IsRequired();
        builder.Property(x => x.PostalCode).HasMaxLength(Address.PostalCodeLength).IsFixedLength().IsRequired();
        builder.Property(x => x.Street).HasMaxLength(Address.StreetMaxLength).IsRequired();
        builder.Property(x => x.Number).HasMaxLength(Address.NumberMaxLength).IsRequired();
        builder.Property(x => x.Complement).HasMaxLength(Address.ComplementMaxLength);
        builder.Property(x => x.District).HasMaxLength(Address.DistrictMaxLength).IsRequired();
        builder.Property(x => x.City).HasMaxLength(Address.CityMaxLength).IsRequired();
        builder.Property(x => x.NormalizedCity).HasMaxLength(Address.CityMaxLength).IsRequired();
        builder.Property(x => x.State).HasMaxLength(Address.StateLength).IsFixedLength().IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(Collaborator.NotesMaxLength);
        builder.Property(x => x.Version).IsConcurrencyToken();

        // Função de interesse é só preferência: excluir a função do catálogo apenas limpa a preferência (sem apagar cadastros).
        builder.HasOne<StaffRole>().WithMany().HasForeignKey(x => x.PreferredRoleId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.Cpf).IsUnique();
        builder.HasIndex(x => x.NormalizedName);
        builder.HasIndex(x => new { x.State, x.NormalizedCity });
        builder.HasIndex(x => x.PreferredRoleId);
    }
}
