using JaviDesk.Domain.Sessions;

namespace JaviDesk.Application.Sessions
{
    public record CreateSessionRequest(Guid? DeviceId, string? PairingCode);
    public record SessionResponse(Guid Id, Guid DeviceId, bool IsGuest, SessionStatus Status, DateTime StartedAt, DateTime? EndedAt);
}
