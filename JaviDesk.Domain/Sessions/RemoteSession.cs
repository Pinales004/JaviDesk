using JaviDesk.Domain.Base;
using JaviDesk.Domain.Devices;

namespace JaviDesk.Domain.Sessions
{
    public class RemoteSession : AuditableEntity
    {
        public Guid DeviceId { get; set; }
        public Device Device { get; set; } = null!;
        public Guid? UserId { get; set; }
        public Guid? RequesterSessionId { get; set; }
        public Guid? HostSessionId { get; set; }
        public bool IsGuest { get; set; }
        public SessionStatus Status { get; set; } = SessionStatus.Pending;
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }

        public bool TryChange(SessionStatus next)
        {
            if (Status is SessionStatus.Ended or SessionStatus.Rejected) return false;
            if (next != SessionStatus.Ended &&
                (Status != SessionStatus.Pending || next is not (SessionStatus.Active or SessionStatus.Rejected)))
                return false;
            Status = next;
            if (next is SessionStatus.Ended or SessionStatus.Rejected) EndedAt = DateTime.UtcNow;
            return true;
        }
    }
}
