using System.Net;
using System.Net.Mail;
using JaviDesk.Application.Auth;
using Microsoft.Extensions.Options;

namespace JaviDesk.Infrastructure.Mail;

public sealed class SmtpRecoveryMailer(IOptionsMonitor<SmtpOptions> options) : IRecoveryMailer
{
    public bool IsConfigured => options.CurrentValue.IsConfigured;

    public async Task SendAsync(string email, string token, CancellationToken ct)
    {
        var smtpOptions = options.CurrentValue;
        if (!smtpOptions.IsConfigured)
            throw new InvalidOperationException("La configuración SMTP está incompleta o no es válida.");

        using var mail = new MailMessage(new MailAddress(smtpOptions.From), new MailAddress(email))
        {
            Subject = "Recupera tu cuenta de JaviDesk",
            Body = $"Copia este código en JaviDesk antes de 15 minutos:\n\n{token}\n\n" +
                "Si no solicitaste el cambio, ignora este correo."
        };
        using var smtp = new SmtpClient(smtpOptions.Host, smtpOptions.Port) { EnableSsl = true };
        if (!string.IsNullOrWhiteSpace(smtpOptions.Username))
            smtp.Credentials = new NetworkCredential(smtpOptions.Username, smtpOptions.Password);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await smtp.SendMailAsync(mail, timeout.Token);
    }
}
