using JaviDesk.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JaviDesk.Infrastructure.Persistence.Configurations.Users
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");
            builder.HasKey(u => u.Id);
            builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512).IsConcurrencyToken();
            builder.Property(u => u.DisplayName).IsRequired().HasMaxLength(120);
            builder.Property(u => u.UsuarioCreacion).HasMaxLength(256);
            builder.Property(u => u.UsuarioModificacion).HasMaxLength(256);
        }
    }
}
