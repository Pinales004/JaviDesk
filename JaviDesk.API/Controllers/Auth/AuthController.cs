using System.Security.Claims;
using JaviDesk.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using JaviDesk.Application.Auth;
using JaviDesk.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace JaviDesk.API.Controllers
{
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _auth;
        public AuthController(AuthService auth) => _auth = auth;

        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
        {
            var result = await _auth.RefreshAsync(request.RefreshToken, ct);
            return result.Success
                ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!))
                : Unauthorized(ApiResponse<AuthResponse>.Fail(result.Message!));
        }

        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
        {
            await _auth.LogoutAsync(request.RefreshToken, ct);
            return NoContent();
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
        {
            var result = await _auth.RegisterAsync(request, ct);
            return result.Success
                ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!))
                : Conflict(ApiResponse<AuthResponse>.Fail(result.Message!));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            var result = await _auth.LoginAsync(request, ct);
            return result.Success
                ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!))
                : Unauthorized(ApiResponse<AuthResponse>.Fail(result.Message!));
        }

        [AllowAnonymous]
        [EnableRateLimiting("password")]
        [HttpPost("forgot-password")]
        public IActionResult ForgotPassword(ForgotPasswordRequest request, [FromServices] RecoveryMailQueue queue)
        {
            if (!queue.TryQueue(request.Email))
                return StatusCode(503, ApiResponse<object>.Fail("El servicio de correo no está disponible."));
            return Accepted(ApiResponse<object>.Ok(message: "Si existe una cuenta, recibirás un código por correo."));
        }

        [AllowAnonymous]
        [EnableRateLimiting("password")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request,
            [FromServices] PasswordRecovery recovery, CancellationToken ct) =>
            await recovery.ResetAsync(request, ct)
                ? Ok(ApiResponse<object>.Ok(message: "Contraseña restablecida. Inicia sesión nuevamente."))
                : BadRequest(ApiResponse<object>.Fail("Código inválido o vencido, o contraseña repetida."));

        [Authorize(Roles = "user")]
        [EnableRateLimiting("password")]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
            return await _auth.ChangePasswordAsync(id, request, ct)
                ? Ok(ApiResponse<object>.Ok(message: "Contraseña cambiada. Inicia sesión nuevamente."))
                : BadRequest(ApiResponse<object>.Fail("Contraseña actual incorrecta o contraseña repetida."));
        }

        [AllowAnonymous]
        [HttpPost("guest")]
        public IActionResult Guest() => Ok(ApiResponse<AuthResponse>.Ok(_auth.GuestToken()));

        [Authorize(Roles = "user")]
        [EnableRateLimiting("password")]
        [HttpPost("sharing-session")]
        public async Task<IActionResult> StartSharingSession([FromServices] IWebHostEnvironment environment,
            [FromServices] IConfiguration configuration, CancellationToken ct)
        {
            if (!environment.IsDevelopment() && !configuration.GetValue<bool>("LocalPublication:Enabled")) return NotFound();
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
            var result = await _auth.StartSharingSessionAsync(id, ct);
            return result.Success ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!)) : Unauthorized();
        }
    }
}
