using System.Security.Cryptography;
using System.Text;
using JaviDesk.Application.Auth;
using JaviDesk.Application.Common;
using JaviDesk.Domain.Devices;
using JaviDesk.Domain.Sessions;
using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Devices
{
    public class DeviceService
    {
        private readonly IDeviceRepository _devices;
        public DeviceService(IDeviceRepository devices) => _devices = devices;

        public async Task<Result<RegisterDeviceResponse>> RegisterAsync(
            Guid? ownerUserId, bool isGuest, RegisterDeviceRequest request, CancellationToken ct = default)
        {
            if (isGuest || ownerUserId is null)
                return Result<RegisterDeviceResponse>.Fail(
                    "Como invitado puedes conectarte a 1 PC con código, pero para guardar dispositivos necesitas una cuenta.");

            if (await _devices.CountByOwnerAsync(ownerUserId.Value, ct) >= 50)
                return Result<RegisterDeviceResponse>.Fail("Alcanzaste el máximo de dispositivos guardados.");

            var pairingCode = GeneratePairingCode();
            var device = new Device
            {
                Id = Guid.NewGuid(),
                OwnerUserId = ownerUserId,
                Name = request.Name.Trim(),
                OperatingSystem = request.OperatingSystem,
                Permission = request.Permission,
                PairingCodeHash = HashCode(pairingCode)
            };
            await _devices.AddAsync(device, ct);
            return Result<RegisterDeviceResponse>.Ok(new RegisterDeviceResponse(ToResponse(device), pairingCode));
        }

        public async Task<IReadOnlyList<DeviceResponse>> ListAsync(Guid ownerUserId, CancellationToken ct = default)
        {
            var devices = await _devices.ListByOwnerAsync(ownerUserId, ct);
            return devices.Select(ToResponse).ToList();
        }

        public async Task<RegisterDeviceResponse?> StartHostAsync(Guid owner, Guid sessionId,
            string installation, string name, CancellationToken ct)
        {
            var hash = HashCode(installation);
            var existing = await _devices.FindInstallationAsync(owner, hash, ct);
            if (existing == null && await _devices.CountByOwnerAsync(owner, ct) >= 50) return null;
            var device = existing ?? new Device { Id = Guid.NewGuid(), OwnerUserId = owner, InstallationHash = hash };
            var code = GeneratePairingCode();
            device.Name = name.Trim();
            device.HostSessionId = sessionId;
            device.OperatingSystem = "Windows";
            device.Permission = DevicePermission.ViewOnly;
            device.IsOnline = true;
            device.LastSeenAt = DateTime.UtcNow;
            device.PairingCodeHash = HashCode(code);
            device.PairingExpiresUtc = DateTime.UtcNow.AddMinutes(10);
            if (existing == null) await _devices.AddAsync(device, ct);
            else await _devices.SaveAsync(ct);
            return new RegisterDeviceResponse(ToResponse(device), code);
        }

        public async Task<bool> PresenceAsync(Guid owner, Guid sessionId, Guid deviceId, bool online, CancellationToken ct)
        {
            var device = await _devices.GetByIdAsync(deviceId, ct);
            if (device == null || device.OwnerUserId != owner || device.HostSessionId != sessionId) return false;
            device.IsOnline = online;
            device.LastSeenAt = DateTime.UtcNow;
            if (!online) device.PairingExpiresUtc = DateTime.UtcNow;
            await _devices.SaveAsync(ct);
            return true;
        }

        private static DeviceResponse ToResponse(Device d) =>
            new(d.Id, d.Name, d.Available(DateTime.UtcNow), d.LastSeenAt, d.OperatingSystem, d.Permission);

        private static string GeneratePairingCode() =>
            RandomNumberGenerator.GetInt32(100_000_000, 1_000_000_000).ToString();

        private static string HashCode(string code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
    }
}
