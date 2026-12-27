using JaviDesk.API.Hubs.Sessions;
using JaviDesk.API.Security;
using JaviDesk.Application.Common;
using JaviDesk.Application.Sessions;
using JaviDesk.Domain.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;

namespace JaviDesk.API.Controllers.Sessions;

[ApiController, Authorize, Route("api/[controller]")]
public class SessionsController(SessionService sessions, IHubContext<RemoteSessionHub> hub) : ControllerBase
{
    [HttpPost, EnableRateLimiting("pairing")]
    public async Task<IActionResult> Create(CreateSessionRequest request, CancellationToken ct)
    {
        if (User.Actor() is not { } actor) return Forbid();
        var result = await sessions.CreateAsync(actor, request, ct);
        return result.Success ? Ok(ApiResponse<SessionResponse>.Ok(result.Data!))
            : BadRequest(ApiResponse<SessionResponse>.Fail(result.Message!));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        if (User.Actor() is not { } actor) return Forbid();
        var session = await sessions.FindAsync(id, actor, ct);
        return session == null ? NotFound() : Ok(ApiResponse<SessionResponse>.Ok(SessionService.ToResponse(session)));
    }

    [HttpGet("{id:guid}/ice")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Ice(Guid id, [FromServices] WebRtcIceServers ice, CancellationToken ct)
    {
        if (User.Actor() is not { } actor) return Forbid();
        if (await sessions.FindAsync(id, actor, ct) is not { Status: SessionStatus.Active })
            return NotFound();
        return Ok(ApiResponse<IReadOnlyList<IceServer>>.Ok(ice.ForSession(id)));
    }

    [HttpGet("pending/{deviceId:guid}"), Authorize(Roles = "user")]
    public async Task<IActionResult> Pending(Guid deviceId, CancellationToken ct)
    {
        if (User.Actor() is not { } actor) return Forbid();
        var result = await sessions.PendingAsync(deviceId, actor, ct);
        return result == null ? NotFound() : Ok(ApiResponse<List<SessionResponse>>.Ok(result));
    }

    [HttpPost("{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id, CancellationToken ct) => Change(id, SessionStatus.Active, ct);
    [HttpPost("{id:guid}/reject")]
    public Task<IActionResult> Reject(Guid id, CancellationToken ct) => Change(id, SessionStatus.Rejected, ct);
    [HttpPost("{id:guid}/end")]
    public Task<IActionResult> End(Guid id, CancellationToken ct) => Change(id, SessionStatus.Ended, ct);

    private async Task<IActionResult> Change(Guid id, SessionStatus status, CancellationToken ct)
    {
        if (User.Actor() is not { } actor) return Forbid();
        var result = await sessions.ChangeAsync(id, actor, status, ct);
        if (result == null) return NotFound(ApiResponse<SessionResponse>.Fail("Solicitud no disponible."));
        await hub.Clients.Group(id.ToString()).SendAsync("SessionChanged", result, ct);
        return Ok(ApiResponse<SessionResponse>.Ok(result));
    }
}
