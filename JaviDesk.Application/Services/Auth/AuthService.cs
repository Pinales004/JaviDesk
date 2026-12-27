using JaviDesk.Application.Common;
using JaviDesk.Application.Services;
using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Auth
{
    public class AuthService
    {
        public const int GuestMaxDevices = 1;

        private readonly IUserRepository _users;
        private readonly IPasswordHasher _hasher;
        private readonly JwtService _jwt;

        private readonly IRefreshTokenProtector _tokens;

        public AuthService(IUserRepository users, IPasswordHasher hasher, JwtService jwt, IRefreshTokenProtector tokens)
        {
            _tokens = tokens;
            _users = users;
            _hasher = hasher;
            _jwt = jwt;
        }

        public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (await _users.GetByEmailAsync(email, ct) is not null)
                return Result<AuthResponse>.Fail("Ya existe una cuenta con ese correo.");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = request.DisplayName.Trim(),
                PasswordHash = _hasher.Hash(request.Password)
            };
            return await StartAsync(user, true, ct);
        }

        public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _users.GetByEmailAsync(email, ct);
            if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
                return Result<AuthResponse>.Fail("Credenciales incorrectas.");

            return await StartAsync(user, false, ct);
        }

        public AuthResponse GuestToken()
        {
            var guestId = $"guest:{Guid.NewGuid()}";
            return new AuthResponse(_jwt.GenerateToken(guestId, guestId, "guest"), _jwt.ExpiryMinutes, true, GuestMaxDevices);
        }

        public async Task<Result<AuthResponse>> StartSharingSessionAsync(Guid id, CancellationToken ct)
        {
            var user = await _users.GetByIdAsync(id, ct);
            return user is null
                ? Result<AuthResponse>.Fail("La cuenta no está disponible.")
                : await StartAsync(user, false, ct);
        }

        public async Task<bool> ChangePasswordAsync(Guid id, ChangePasswordRequest request, CancellationToken ct)
        {
            var user = await _users.GetByIdAsync(id, ct);
            return user != null && request.CurrentPassword != request.NewPassword
                && _hasher.Verify(request.CurrentPassword, user.PasswordHash)
                && await _users.UpdatePasswordAsync(user, _hasher.Hash(request.NewPassword), ct);
        }

        private async Task<Result<AuthResponse>> StartAsync(User user, bool register, CancellationToken ct)
        {
            var session = new RefreshSession
            {
                UserId = user.Id,
                PasswordVersion = _jwt.PasswordVersion(user.PasswordHash),
                ExpiresUtc = DateTime.UtcNow.AddDays(7)
            };
            var response = Issue(user, session);
            await _users.StartSessionAsync(session, register ? user : null, ct);
            return response;
        }

        private Result<AuthResponse> Issue(User user, RefreshSession session) =>
            Result<AuthResponse>.Ok(new AuthResponse(
                _jwt.GenerateToken(user.Id.ToString(), user.Email, "user", session.Id),
                _jwt.ExpiryMinutes, false, int.MaxValue, _tokens.Protect(session.Id, session.Version),
                DateTime.SpecifyKind(session.ExpiresUtc, DateTimeKind.Utc)));

        public async Task<Result<AuthResponse>> RefreshAsync(string token, CancellationToken ct)
        {
            var invalid = Result<AuthResponse>.Fail("Sesión inválida o vencida.");
            if (!_tokens.TryRead(token, out var id, out var version)) return invalid;
            var session = await _users.GetSessionAsync(id, ct);
            if (session == null || !session.IsActive(DateTime.UtcNow)) return invalid;
            var user = await _users.GetByIdAsync(session.UserId, ct);
            if (user == null || session.PasswordVersion != _jwt.PasswordVersion(user.PasswordHash))
                return invalid;

            if (session.Rotate(version, DateTime.UtcNow))
            {
                var response = Issue(user, session);
                if (await _users.SaveRotationAsync(ct)) return response;
            }
            // Un token anterior o dos renovaciones concurrentes invalidan la sesión completa.
            await _users.RevokeSessionAsync(id, ct);
            return invalid;
        }

        public async Task LogoutAsync(string token, CancellationToken ct)
        {
            if (_tokens.TryRead(token, out var id, out _))
                await _users.RevokeSessionAsync(id, ct);
        }

        public async Task<bool> IsActiveAsync(Guid userId, Guid sessionId, CancellationToken ct)
        {
            var session = await _users.GetSessionAsync(sessionId, ct);
            if (session == null || session.UserId != userId || !session.IsActive(DateTime.UtcNow)) return false;
            var user = await _users.GetByIdAsync(userId, ct);
            return user != null && session.PasswordVersion == _jwt.PasswordVersion(user.PasswordHash);
        }
    }
}
