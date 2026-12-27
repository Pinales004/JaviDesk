using JaviDesk.Domain.Devices;

namespace JaviDesk.Application.Devices
{
    public record RegisterDeviceRequest(string Name, string? OperatingSystem, DevicePermission Permission);
    public record DeviceResponse(Guid Id, string Name, bool IsOnline, DateTime? LastSeenAt, string? OperatingSystem, DevicePermission Permission);
    public record RegisterDeviceResponse(DeviceResponse Device, string PairingCode);
}
