using System.Security.Claims;
using JaviDesk.Application.Common;
using JaviDesk.Application.Sessions;
using JaviDesk.Domain.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JaviDesk.API.Controllers.Sessions
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class SessionsController : ControllerBase
    {
        private readonly SessionService _sessions;
        public SessionsController(SessionService sessions) => _sessions = sessions;

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSessionRequest request, CancellationToken ct)
        {
            var result = await _sessions.CreateAsync(CurrentUserId(), User.IsInRole("guest"), request, ct);
            return result.Success
                ? Ok(ApiResponse<SessionResponse>.Ok(result.Data!))
                : BadRequest(ApiResponse<SessionResponse>.Fail(result.Message!));
        }

        [HttpPost("{id:guid}/approve")]
        public Task<IActionResult> Approve(Guid id, CancellationToken ct) => Change(id, SessionStatus.Active, ct);

        [HttpPost("{id:guid}/reject")]
        public Task<IActionResult> Reject(Guid id, CancellationToken ct) => Change(id, SessionStatus.Rejected, ct);

        [HttpPost("{id:guid}/end")]
        public Task<IActionResult> End(Guid id, CancellationToken ct) => Change(id, SessionStatus.Ended, ct);

        private async Task<IActionResult> Change(Guid id, SessionStatus status, CancellationToken ct)
        {
            var result = await _sessions.ChangeStatusAsync(id, status, ct);
            return result.Success
                ? Ok(ApiResponse<SessionResponse>.Ok(result.Data!))
                : BadRequest(ApiResponse<SessionResponse>.Fail(result.Message!));
        }

        private Guid? CurrentUserId() =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
    }
}
