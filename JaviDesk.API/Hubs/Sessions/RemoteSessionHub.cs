using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace JaviDesk.API.Hubs.Sessions
{
    [Authorize]
    public class RemoteSessionHub : Hub
    {
        public Task JoinSession(string sessionId) =>
            Groups.AddToGroupAsync(Context.ConnectionId, sessionId);

        public Task LeaveSession(string sessionId) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);

        public Task SendSignal(string sessionId, string type, string payload) =>
            Clients.OthersInGroup(sessionId).SendAsync("SignalReceived", type, payload);
    }
}
