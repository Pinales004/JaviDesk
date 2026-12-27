namespace JaviDesk.Domain.Users;

public sealed class RefreshSession
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public required string PasswordVersion { get; init; }
    public DateTime ExpiresUtc { get; init; }
    public bool Revoked { get; private set; }

    public bool IsActive(DateTime now) => !Revoked && ExpiresUtc > now;

    public bool Rotate(Guid presentedVersion, DateTime now)
    {
        if (!IsActive(now)) return false;
        if (Version != presentedVersion)
        {
            Revoked = true;
            return false;
        }
        Version = Guid.NewGuid();
        return true;
    }
}
