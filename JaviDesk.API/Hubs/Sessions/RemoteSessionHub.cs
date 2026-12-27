using JaviDesk.API.Security;
using JaviDesk.Application.Auth;
using JaviDesk.Application.Sessions;
using JaviDesk.Domain.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace JaviDesk.API.Hubs.Sessions;

[Authorize]
public class RemoteSessionHub(SessionService sessions, AuthService auth) : Hub
{
    private async Task<(RemoteSession Session, SessionActor Actor)> Participant(Guid id)
    {
        var ct = Context.ConnectionAborted;
        var actor = Context.User?.Actor();
        if (actor == null || actor.UserId is Guid user && !await auth.IsActiveAsync(user, actor.Key, ct))
            throw new HubException("Sesión no disponible.");
        var session = await sessions.FindAsync(id, actor, ct);
        if (session == null || session.HostSessionId != session.Device.HostSessionId ||
            session.Status is SessionStatus.Ended or SessionStatus.Rejected)
            throw new HubException("Sesión no disponible.");
        return (session, actor);
    }

    public async Task JoinSession(Guid sessionId)
    {
        await Participant(sessionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId.ToString());
        Context.Items[sessionId] = true;
    }

    public Task LeaveSession(Guid sessionId)
    {
        Context.Items.Remove(sessionId);
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId.ToString());
    }

    public async Task SendSignal(Guid sessionId, string type, string payload)
    {
        var (session, actor) = await Participant(sessionId);
        var host = session.HostSessionId == actor.Key;
        if (!Context.Items.ContainsKey(sessionId) || session.Status != SessionStatus.Active ||
            !session.Device.Available(DateTime.UtcNow) || string.IsNullOrEmpty(payload) || payload.Length > 24000 ||
            type != (host ? "offer" : "answer"))
            throw new HubException("Señal no permitida.");
        await Clients.OthersInGroup(sessionId.ToString()).SendAsync("SignalReceived", type, payload);
    }
}
