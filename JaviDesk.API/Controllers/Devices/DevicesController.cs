using System.Security.Claims;
using JaviDesk.Application.Common;
using JaviDesk.Application.Devices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JaviDesk.API.Controllers.Devices
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class DevicesController : ControllerBase
    {
        private readonly DeviceService _devices;
        public DevicesController(DeviceService devices) => _devices = devices;

        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest request, CancellationToken ct)
        {
            var result = await _devices.RegisterAsync(CurrentUserId(), IsGuest(), request, ct);
            return result.Success
                ? Ok(ApiResponse<RegisterDeviceResponse>.Ok(result.Data!))
                : BadRequest(ApiResponse<RegisterDeviceResponse>.Fail(result.Message!));
        }

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct)
        {
            if (CurrentUserId() is not { } userId)
                return Ok(ApiResponse<IReadOnlyList<DeviceResponse>>.Ok(Array.Empty<DeviceResponse>()));
            var devices = await _devices.ListAsync(userId, ct);
            return Ok(ApiResponse<IReadOnlyList<DeviceResponse>>.Ok(devices));
        }

        private bool IsGuest() => User.IsInRole("guest");
        private Guid? CurrentUserId() =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
    }
}
