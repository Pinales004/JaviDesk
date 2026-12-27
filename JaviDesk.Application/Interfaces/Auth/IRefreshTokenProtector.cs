namespace JaviDesk.Application.Auth;

public interface IRefreshTokenProtector
{
    string Protect(Guid session, Guid version);
    bool TryRead(string token, out Guid session, out Guid version);
}
