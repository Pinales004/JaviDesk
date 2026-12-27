using JaviDesk.Domain.Devices;
using JaviDesk.Domain.Sessions;
using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Devices
{
    public interface IDeviceRepository
    {
        Task<int> CountByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);
        Task AddAsync(Device device, CancellationToken ct = default);
        Task<Device?> FindInstallationAsync(Guid owner, string hash, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
        Task<IReadOnlyList<Device>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);
        Task<Device?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<Device?> GetByPairingCodeHashAsync(string pairingCodeHash, CancellationToken ct = default);
    }
}
