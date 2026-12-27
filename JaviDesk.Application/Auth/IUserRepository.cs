using JaviDesk.Domain.Devices;
using JaviDesk.Domain.Sessions;
using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Auth
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task AddAsync(User user, CancellationToken ct = default);
    }
}
