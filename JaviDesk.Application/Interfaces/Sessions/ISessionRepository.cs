using JaviDesk.Domain.Sessions;

namespace JaviDesk.Application.Sessions
{
    public interface ISessionRepository
    {
        Task<bool> TryAddAsync(RemoteSession session, CancellationToken ct = default);
        Task<RemoteSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<bool> TryUpdateAsync(RemoteSession session, CancellationToken ct = default);
        Task<List<RemoteSession>> PendingAsync(Guid deviceId, CancellationToken ct);
    }
}
