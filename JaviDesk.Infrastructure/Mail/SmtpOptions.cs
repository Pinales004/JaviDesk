using System.Net.Mail;

namespace JaviDesk.Infrastructure.Mail;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string From { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public bool RequireAuthentication { get; set; } = true;

    internal bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        Port is >= 1 and <= 65535 &&
        MailAddress.TryCreate(From, out _) &&
        ((!RequireAuthentication && string.IsNullOrWhiteSpace(Username) && string.IsNullOrWhiteSpace(Password)) ||
         (!string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password)));
}
