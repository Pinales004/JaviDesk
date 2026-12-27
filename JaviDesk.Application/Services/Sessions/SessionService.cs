using System.Security.Cryptography;
using System.Text;
using JaviDesk.Application.Common;
using JaviDesk.Application.Devices;
using JaviDesk.Domain.Sessions;

namespace JaviDesk.Application.Sessions;

public record SessionActor(Guid? UserId, Guid Key)
{
    public bool Guest => UserId is null;
}

public class SessionService(ISessionRepository sessions, IDeviceRepository devices)
{
    public async Task<Result<SessionResponse>> CreateAsync(SessionActor actor, CreateSessionRequest request, CancellationToken ct)
    {
        var code = request.PairingCode?.Trim();
        var invalid = Result<SessionResponse>.Fail("Código inválido o equipo no disponible.");
        if ((request.DeviceId is null) == (code is null) || actor.Key == Guid.Empty) return invalid;
        if (code != null && (code.Length != 9 || !code.All(char.IsAsciiDigit))) return invalid;
        var device = request.DeviceId is Guid id
            ? await devices.GetByIdAsync(id, ct)
            : await devices.GetByPairingCodeHashAsync(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code!))), ct);
        var now = DateTime.UtcNow;
        if (device?.HostSessionId == null || !device.Available(now) || device.HostSessionId == actor.Key ||
            (code == null && (actor.Guest || device.OwnerUserId != actor.UserId)) ||
            (code != null && !(device.PairingExpiresUtc > now))) return invalid;
        var session = new RemoteSession
        {
            Id = Guid.NewGuid(), DeviceId = device.Id, UserId = actor.UserId,
            RequesterSessionId = actor.Key, HostSessionId = device.HostSessionId,
            IsGuest = actor.Guest, Status = SessionStatus.Pending, StartedAt = now
        };
        if (!await sessions.TryAddAsync(session, ct))
            return Result<SessionResponse>.Fail("Inicia sesión para acceder a otro equipo.");
        return Result<SessionResponse>.Ok(ToResponse(session));
    }

    private static bool Host(RemoteSession s, SessionActor actor) =>
        !actor.Guest && s.Device.OwnerUserId == actor.UserId && s.HostSessionId == actor.Key &&
        s.Device.HostSessionId == actor.Key;

    public async Task<RemoteSession?> FindAsync(Guid id, SessionActor actor, CancellationToken ct)
    {
        var s = await sessions.GetByIdAsync(id, ct);
        return s != null && (Host(s, actor) || (s.RequesterSessionId == actor.Key &&
            s.UserId == actor.UserId && s.IsGuest == actor.Guest)) ? s : null;
    }

    public async Task<List<SessionResponse>?> PendingAsync(Guid deviceId, SessionActor actor, CancellationToken ct)
    {
        var device = await devices.GetByIdAsync(deviceId, ct);
        if (device == null || actor.Guest || device.OwnerUserId != actor.UserId || device.HostSessionId != actor.Key)
            return null;
        return (await sessions.PendingAsync(deviceId, ct)).Where(s => s.HostSessionId == actor.Key)
            .Select(ToResponse).ToList();
    }

    public async Task<SessionResponse?> ChangeAsync(Guid id, SessionActor actor, SessionStatus next, CancellationToken ct)
    {
        var s = await FindAsync(id, actor, ct);
        if (s == null || next != SessionStatus.Ended && !Host(s, actor)) return null;
        if (next == SessionStatus.Active && (!s.Device.Available(DateTime.UtcNow) ||
            s.StartedAt <= DateTime.UtcNow.AddMinutes(-5))) return null;
        if (!s.TryChange(next) || !await sessions.TryUpdateAsync(s, ct)) return null;
        return ToResponse(s);
    }

    public static SessionResponse ToResponse(RemoteSession s) =>
        new(s.Id, s.DeviceId, s.IsGuest, s.Status, s.StartedAt, s.EndedAt);
}
