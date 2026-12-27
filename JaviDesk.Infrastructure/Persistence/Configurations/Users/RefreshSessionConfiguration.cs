using JaviDesk.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JaviDesk.Infrastructure.Persistence.Configurations.Users;

public sealed class RefreshSessionConfiguration : IEntityTypeConfiguration<RefreshSession>
{
    public void Configure(EntityTypeBuilder<RefreshSession> builder)
    {
        builder.HasKey(s => s.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(s => s.Version).IsConcurrencyToken();
        builder.Property(s => s.Revoked).IsConcurrencyToken();
        builder.Property(s => s.PasswordVersion).HasMaxLength(44);
        builder.HasIndex(s => s.ExpiresUtc);
    }
}
