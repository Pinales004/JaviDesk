using JaviDesk.Application.Auth;
using JaviDesk.Domain.Users;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JaviDesk.Infrastructure.Repositories.Auth
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;
        public UserRepository(ApplicationDbContext context) => _context = context;

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

        public async Task<bool> UpdatePasswordAsync(User user, string passwordHash, CancellationToken ct)
        {
            user.PasswordHash = passwordHash;
            try
            {
                await _context.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
        }

        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
            _context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        public async Task StartSessionAsync(RefreshSession session, User? newUser, CancellationToken ct)
        {
            if (newUser != null) _context.Users.Add(newUser);
            _context.RefreshSessions.Add(session);
            await _context.SaveChangesAsync(ct);
        }

        public Task<RefreshSession?> GetSessionAsync(Guid id, CancellationToken ct) =>
            _context.RefreshSessions.SingleOrDefaultAsync(s => s.Id == id, ct);

        public async Task<bool> SaveRotationAsync(CancellationToken ct)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
        }

        public Task RevokeSessionAsync(Guid id, CancellationToken ct) =>
            _context.RefreshSessions.Where(s => s.Id == id && !s.Revoked)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.Revoked, true), ct);
    }
}
