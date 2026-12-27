using JaviDesk.Application.Auth;
using JaviDesk.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace JaviDesk.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _auth;
        public AuthController(AuthService auth) => _auth = auth;

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
        {
            var result = await _auth.RegisterAsync(request, ct);
            return result.Success
                ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!))
                : Conflict(ApiResponse<AuthResponse>.Fail(result.Message!));
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            var result = await _auth.LoginAsync(request, ct);
            return result.Success
                ? Ok(ApiResponse<AuthResponse>.Ok(result.Data!))
                : Unauthorized(ApiResponse<AuthResponse>.Fail(result.Message!));
        }

        [HttpPost("guest")]
        public IActionResult Guest() => Ok(ApiResponse<AuthResponse>.Ok(_auth.GuestToken()));
    }
}
