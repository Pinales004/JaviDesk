namespace JaviDesk.Application.Auth;

public interface IRecoveryMailer
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string token, CancellationToken ct);
}
