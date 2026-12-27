using JaviDesk.Domain.Devices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JaviDesk.Infrastructure.Persistence.Configurations.Devices
{
    public class DeviceConfiguration : IEntityTypeConfiguration<Device>
    {
        public void Configure(EntityTypeBuilder<Device> builder)
        {
            builder.ToTable("Devices");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.Name).IsRequired().HasMaxLength(120);
            builder.Property(d => d.PairingCodeHash).IsRequired().HasMaxLength(128);
            builder.HasIndex(d => d.PairingCodeHash);
            builder.Property(d => d.InstallationHash).HasMaxLength(64);
            builder.HasIndex(d => new { d.OwnerUserId, d.InstallationHash }).IsUnique();
            builder.Property(d => d.HostSessionId).IsConcurrencyToken();
            builder.Property(d => d.Permission).HasConversion<int>();
            builder.Property(d => d.OperatingSystem).HasMaxLength(120);
            builder.Property(d => d.UsuarioCreacion).HasMaxLength(256);
            builder.Property(d => d.UsuarioModificacion).HasMaxLength(256);
            builder.HasOne(d => d.Owner)
                .WithMany(u => u.Devices)
                .HasForeignKey(d => d.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);
            builder.HasIndex(d => d.OwnerUserId);
        }
    }
}
