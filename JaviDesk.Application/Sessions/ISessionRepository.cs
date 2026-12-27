using JaviDesk.Domain.Sessions;

namespace JaviDesk.Application.Sessions
{
    public interface ISessionRepository
    {
        Task AddAsync(RemoteSession session, CancellationToken ct = default);
        Task<RemoteSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task UpdateAsync(RemoteSession session, CancellationToken ct = default);
    }
}
