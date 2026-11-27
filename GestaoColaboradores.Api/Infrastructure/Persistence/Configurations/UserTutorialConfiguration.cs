using GestaoColaboradores.Api.Domain.Tutorials;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Configurations;

internal sealed class UserTutorialConfiguration : IEntityTypeConfiguration<UserTutorial>
{
    public void Configure(EntityTypeBuilder<UserTutorial> builder)
    {
        builder.ToTable("user_tutorials");
        builder.HasKey(x => new { x.UserId, x.Tutorial });
        builder.Property(x => x.CompletedAt).IsRequired();
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
