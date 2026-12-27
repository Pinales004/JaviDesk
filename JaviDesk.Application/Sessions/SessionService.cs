using System.Security.Cryptography;
using System.Text;
using JaviDesk.Application.Common;
using JaviDesk.Application.Devices;
using JaviDesk.Domain.Sessions;

namespace JaviDesk.Application.Sessions
{
    public class SessionService
    {
        private readonly ISessionRepository _sessions;
        private readonly IDeviceRepository _devices;

        public SessionService(ISessionRepository sessions, IDeviceRepository devices)
        {
            _sessions = sessions;
            _devices = devices;
        }

        public async Task<Result<SessionResponse>> CreateAsync(
            Guid? userId, bool isGuest, CreateSessionRequest request, CancellationToken ct = default)
        {
            var device = request.DeviceId is { } id
                ? await _devices.GetByIdAsync(id, ct)
                : request.PairingCode is { Length: > 0 } code
                    ? await _devices.GetByPairingCodeHashAsync(HashCode(code), ct)
                    : null;

            if (device is null)
                return Result<SessionResponse>.Fail("Dispositivo no encontrado o código inválido.");

            if (!isGuest && device.OwnerUserId != userId && request.PairingCode is null)
                return Result<SessionResponse>.Fail("Ese dispositivo no te pertenece.");

            var session = new RemoteSession
            {
                Id = Guid.NewGuid(),
                DeviceId = device.Id,
                UserId = isGuest ? null : userId,
                IsGuest = isGuest,
                Status = SessionStatus.Pending,
                StartedAt = DateTime.UtcNow
            };
            await _sessions.AddAsync(session, ct);
            return Result<SessionResponse>.Ok(ToResponse(session));
        }

        public async Task<Result<SessionResponse>> ChangeStatusAsync(Guid sessionId, SessionStatus status, CancellationToken ct = default)
        {
            var session = await _sessions.GetByIdAsync(sessionId, ct);
            if (session is null) return Result<SessionResponse>.Fail("Sesión no encontrada.");
            if (session.Status is SessionStatus.Ended or SessionStatus.Rejected)
                return Result<SessionResponse>.Fail("La sesión ya terminó.");

            session.Status = status;
            if (status is SessionStatus.Ended or SessionStatus.Rejected)
                session.EndedAt = DateTime.UtcNow;
            await _sessions.UpdateAsync(session, ct);
            return Result<SessionResponse>.Ok(ToResponse(session));
        }

        private static SessionResponse ToResponse(RemoteSession s) =>
            new(s.Id, s.DeviceId, s.IsGuest, s.Status, s.StartedAt, s.EndedAt);

        private static string HashCode(string code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim())));
    }
}
