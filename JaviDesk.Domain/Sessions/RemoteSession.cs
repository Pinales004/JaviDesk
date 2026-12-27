using JaviDesk.Domain.Base;
using JaviDesk.Domain.Devices;

namespace JaviDesk.Domain.Sessions
{
    public class RemoteSession : AuditableEntity
    {
        public Guid DeviceId { get; set; }
        public Device Device { get; set; } = null!;
        public Guid? UserId { get; set; }
        public bool IsGuest { get; set; }
        public SessionStatus Status { get; set; } = SessionStatus.Pending;
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
    }
}
