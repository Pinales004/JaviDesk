using JaviDesk.Domain.Base;
using JaviDesk.Domain.Users;
using JaviDesk.Domain.Devices;

namespace JaviDesk.Domain.Devices
{
    public class Device : AuditableEntity
    {
        public Guid? OwnerUserId { get; set; }
        public User? Owner { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PairingCodeHash { get; set; } = string.Empty;
        public DevicePermission Permission { get; set; } = DevicePermission.Control;
        public bool IsOnline { get; set; }
        public string? InstallationHash { get; set; }
        public Guid? HostSessionId { get; set; }
        public DateTime? PairingExpiresUtc { get; set; }
        public bool Available(DateTime now) => IsOnline && LastSeenAt >= now.AddSeconds(-30);
        public DateTime? LastSeenAt { get; set; }
        public string? OperatingSystem { get; set; }
    }
}
