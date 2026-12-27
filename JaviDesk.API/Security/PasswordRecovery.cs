using System.Security.Cryptography;
using System.Threading.Channels;
using JaviDesk.Application.Auth;
using JaviDesk.Domain.Users;
using Microsoft.AspNetCore.DataProtection;

namespace JaviDesk.API.Security;

public sealed class PasswordRecovery(IDataProtectionProvider protection, IUserRepository users,
    IPasswordHasher hasher)
{
    private ITimeLimitedDataProtector Protector(User user) =>
        protection.CreateProtector("JaviDesk.PasswordReset.v1", user.Id.ToString())
            .ToTimeLimitedDataProtector();

    public async Task<string?> IssueAsync(string email, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(email, ct);
        return user == null ? null : Protector(user).Protect(user.PasswordHash, TimeSpan.FromMinutes(15));
    }

    public async Task<bool> ResetAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        if (user == null) return false;
        try
        {
            if (Protector(user).Unprotect(request.Token) != user.PasswordHash) return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
        return !hasher.Verify(request.NewPassword, user.PasswordHash)
            && await users.UpdatePasswordAsync(user, hasher.Hash(request.NewPassword), ct);
    }
}

public sealed class RecoveryMailQueue(IServiceScopeFactory scopes, IRecoveryMailer mailer,
    ILogger<RecoveryMailQueue> logger) : BackgroundService
{
    private readonly Channel<string> _emails = Channel.CreateBounded<string>(100);

    public bool TryQueue(string email) =>
        mailer.IsConfigured && _emails.Writer.TryWrite(email.Trim().ToLowerInvariant());

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var email in _emails.Reader.ReadAllAsync(ct))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var recovery = scope.ServiceProvider.GetRequiredService<PasswordRecovery>();
                var token = await recovery.IssueAsync(email, ct);
                if (token == null) continue;

                await mailer.SendAsync(email, token, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError("Falló el envío de recuperación ({ErrorType}).", ex.GetType().Name);
            }
        }
    }
}
