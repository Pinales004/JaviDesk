using JaviDesk.Application.Devices;
using JaviDesk.Domain.Devices;
using JaviDesk.Domain.Sessions;
using JaviDesk.Domain.Users;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JaviDesk.Infrastructure.Repositories.Devices
{
    public class DeviceRepository : IDeviceRepository
    {
        private readonly ApplicationDbContext _context;
        public DeviceRepository(ApplicationDbContext context) => _context = context;
        public Task<Device?> FindInstallationAsync(Guid owner, string hash, CancellationToken ct) =>
            _context.Devices.SingleOrDefaultAsync(d => d.OwnerUserId == owner && d.InstallationHash == hash, ct);
        public Task SaveAsync(CancellationToken ct) => _context.SaveChangesAsync(ct);

        public Task<int> CountByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            _context.Devices.CountAsync(d => d.OwnerUserId == ownerUserId, ct);

        public async Task AddAsync(Device device, CancellationToken ct = default)
        {
            await _context.Devices.AddAsync(device, ct);
            await _context.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<Device>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            await _context.Devices
                .Where(d => d.OwnerUserId == ownerUserId)
                .OrderBy(d => d.Name)
                .ToListAsync(ct);

        public Task<Device?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            _context.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);

        public Task<Device?> GetByPairingCodeHashAsync(string pairingCodeHash, CancellationToken ct = default) =>
            _context.Devices.FirstOrDefaultAsync(d => d.PairingCodeHash == pairingCodeHash, ct);
    }
}
