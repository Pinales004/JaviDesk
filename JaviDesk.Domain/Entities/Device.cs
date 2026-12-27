using JaviDesk.Domain.Base;
using JaviDesk.Domain.Enums;

namespace JaviDesk.Domain.Entities
{
    public class Device : AuditableEntity
    {
        public Guid? OwnerUserId { get; set; }
        public User? Owner { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PairingCodeHash { get; set; } = string.Empty;
        public DevicePermission Permission { get; set; } = DevicePermission.Control;
        public bool IsOnline { get; set; }
        public DateTime? LastSeenAt { get; set; }
        public string? OperatingSystem { get; set; }
    }
}
