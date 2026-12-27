using System.Security.Cryptography;
using System.Text;

namespace JaviDesk.API.Security;

public sealed record IceServer(string[] Urls, string? Username = null, string? Credential = null);

public sealed class WebRtcIceServers(IConfiguration configuration)
{
    public IReadOnlyList<IceServer> ForSession(Guid sessionId)
    {
        var servers = new List<IceServer>();
        var stun = ReadUrls("StunUrls", "stun:");
        if (stun.Length > 0) servers.Add(new IceServer(stun));

        var turn = ReadUrls("TurnUrls", "turn:", "turns:");
        var secret = configuration["WebRtc:TurnSecret"];
        if (turn.Length > 0 && !string.IsNullOrWhiteSpace(secret))
        {
            // coturn REST credentials expire and never expose the shared secret.
            var expiry = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
            var username = FormattableString.Invariant($"{expiry}:{sessionId:N}");
            var credential = Convert.ToBase64String(HMACSHA1.HashData(
                Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(username)));
            servers.Add(new IceServer(turn, username, credential));
        }

        return servers;
    }

    private string[] ReadUrls(string name, params string[] schemes) =>
        (configuration[$"WebRtc:{name}"] ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(url => schemes.Any(scheme => url.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)))
        .ToArray();
}
