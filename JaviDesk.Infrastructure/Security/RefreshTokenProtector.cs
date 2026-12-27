using System.Security.Cryptography;
using JaviDesk.Application.Auth;
using Microsoft.AspNetCore.DataProtection;

namespace JaviDesk.Infrastructure.Security;

public sealed class RefreshTokenProtector(IDataProtectionProvider provider) : IRefreshTokenProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("JaviDesk.RefreshToken.v1");

    public string Protect(Guid session, Guid version) => _protector.Protect($"{session:N}.{version:N}");

    public bool TryRead(string token, out Guid session, out Guid version)
    {
        session = version = Guid.Empty;
        try
        {
            var parts = _protector.Unprotect(token).Split('.');
            return parts.Length == 2 && Guid.TryParseExact(parts[0], "N", out session)
                && Guid.TryParseExact(parts[1], "N", out version);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
