using JaviDesk.Application.Common;
using JaviDesk.Application.Services;
using JaviDesk.Domain.Devices;
using JaviDesk.Domain.Sessions;
using JaviDesk.Domain.Users;

namespace JaviDesk.Application.Auth
{
    public class AuthService
    {
        public const int GuestMaxDevices = 1;

        private readonly IUserRepository _users;
        private readonly IPasswordHasher _hasher;
        private readonly JwtService _jwt;

        public AuthService(IUserRepository users, IPasswordHasher hasher, JwtService jwt)
        {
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
            await _users.AddAsync(user, ct);
            return Result<AuthResponse>.Ok(BuildResponse(user.Id.ToString(), user.Email, "user", isGuest: false));
        }

        public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _users.GetByEmailAsync(email, ct);
            if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
                return Result<AuthResponse>.Fail("Credenciales incorrectas.");

            return Result<AuthResponse>.Ok(BuildResponse(user.Id.ToString(), user.Email, "user", isGuest: false));
        }

        public AuthResponse GuestToken()
        {
            var guestId = $"guest:{Guid.NewGuid()}";
            return BuildResponse(guestId, guestId, "guest", isGuest: true);
        }

        private AuthResponse BuildResponse(string id, string name, string role, bool isGuest)
        {
            var token = _jwt.GenerateToken(id, name, role);
            return new AuthResponse(token, 60, isGuest, isGuest ? GuestMaxDevices : int.MaxValue);
        }
    }
}
