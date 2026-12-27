using JaviDesk.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JaviDesk.Infrastructure.Persistence.Configurations.Sessions
{
    public class RemoteSessionConfiguration : IEntityTypeConfiguration<RemoteSession>
    {
        public void Configure(EntityTypeBuilder<RemoteSession> builder)
        {
            builder.ToTable("RemoteSessions");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Status).HasConversion<int>().IsConcurrencyToken();
            builder.HasIndex(s => s.RequesterSessionId);
            builder.Property(s => s.UsuarioCreacion).HasMaxLength(256);
            builder.Property(s => s.UsuarioModificacion).HasMaxLength(256);
            builder.HasOne(s => s.Device)
                .WithMany()
                .HasForeignKey(s => s.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(s => s.DeviceId);
            builder.HasIndex(s => s.UserId);
        }
    }
}
