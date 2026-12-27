using System.Security.Claims;
using JaviDesk.Application.Sessions;

namespace JaviDesk.API.Security;

public static class SessionIdentity
{
    public static SessionActor? Actor(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (principal.IsInRole("guest") && sub?.StartsWith("guest:", StringComparison.Ordinal) == true &&
            Guid.TryParse(sub[6..], out var guest)) return new(null, guest);
        return principal.IsInRole("user") && Guid.TryParse(sub, out var user) &&
            Guid.TryParse(principal.FindFirstValue("session_id"), out var session) ? new(user, session) : null;
    }
}
