using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Auth
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task StartSessionAsync(RefreshSession session, User? newUser, CancellationToken ct);
        Task<RefreshSession?> GetSessionAsync(Guid id, CancellationToken ct);
        Task<bool> SaveRotationAsync(CancellationToken ct);
        Task RevokeSessionAsync(Guid id, CancellationToken ct);
        Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<bool> UpdatePasswordAsync(User user, string passwordHash, CancellationToken ct);
    }
}
