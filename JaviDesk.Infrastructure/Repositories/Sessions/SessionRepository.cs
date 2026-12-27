using JaviDesk.Application.Sessions;
using JaviDesk.Domain.Sessions;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JaviDesk.Infrastructure.Repositories.Sessions
{
    public class SessionRepository : ISessionRepository
    {
        private readonly ApplicationDbContext _context;
        public SessionRepository(ApplicationDbContext context) => _context = context;

        public async Task<bool> TryAddAsync(RemoteSession session, CancellationToken ct = default)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            if (session.IsGuest && await _context.RemoteSessions.AnyAsync(s =>
                s.RequesterSessionId == session.RequesterSessionId && s.DeviceId != session.DeviceId, ct))
                return false;
            await _context.RemoteSessions.AddAsync(session, ct);
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        }

        public Task<RemoteSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.RemoteSessions.Include(s => s.Device).FirstOrDefaultAsync(s => s.Id == id, ct);

        public Task<List<RemoteSession>> PendingAsync(Guid deviceId, CancellationToken ct) =>
            _context.RemoteSessions.AsNoTracking().Where(s => s.DeviceId == deviceId &&
                s.Status == SessionStatus.Pending && s.StartedAt > DateTime.UtcNow.AddMinutes(-5))
                .OrderByDescending(s => s.StartedAt).Take(20).ToListAsync(ct);

        public async Task<bool> TryUpdateAsync(RemoteSession session, CancellationToken ct = default)
        {
            try { await _context.SaveChangesAsync(ct); return true; }
            catch (DbUpdateConcurrencyException) { return false; }
        }
    }
}
