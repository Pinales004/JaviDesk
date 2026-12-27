using System.ComponentModel.DataAnnotations;
using JaviDesk.API.Security;
using JaviDesk.Application.Common;
using JaviDesk.Application.Devices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JaviDesk.API.Controllers.Devices;

public record HostRequest([Required, RegularExpression("^[a-f0-9]{64}$")] string Installation,
    [Required, MaxLength(120)] string Name);

[ApiController, Authorize(Roles = "user"), Route("api/host")]
public class HostController(DeviceService devices) : ControllerBase
{
    [HttpPost, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Start(HostRequest request, CancellationToken ct)
    {
        if (User.Actor() is not { UserId: Guid owner } actor) return Forbid();
        var result = await devices.StartHostAsync(owner, actor.Key, request.Installation, request.Name, ct);
        return result == null ? Conflict() : Ok(ApiResponse<RegisterDeviceResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/presence")]
    public async Task<IActionResult> Presence(Guid id, [FromBody] bool online, CancellationToken ct)
    {
        if (User.Actor() is not { UserId: Guid owner } actor) return Forbid();
        return await devices.PresenceAsync(owner, actor.Key, id, online, ct) ? NoContent() : NotFound();
    }
}
