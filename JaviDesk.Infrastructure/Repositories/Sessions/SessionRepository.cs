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

        public async Task AddAsync(RemoteSession session, CancellationToken ct = default)
        {
            await _context.RemoteSessions.AddAsync(session, ct);
            await _context.SaveChangesAsync(ct);
        }

        public Task<RemoteSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.RemoteSessions.FirstOrDefaultAsync(s => s.Id == id, ct);

        public async Task UpdateAsync(RemoteSession session, CancellationToken ct = default)
        {
            _context.RemoteSessions.Update(session);
            await _context.SaveChangesAsync(ct);
        }
    }
}
