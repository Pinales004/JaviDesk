using JaviDesk.Domain.Entities;

namespace JaviDesk.Application.Auth
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task AddAsync(User user, CancellationToken ct = default);
    }
}
