using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Notifications;
using SalesPlatform.Infrastructure.Configuration;

namespace SalesPlatform.Infrastructure.Notifications;

public sealed class SmtpEmailSender(ILogger<SmtpEmailSender> logger, SmtpOptions smtpOptions)
    : IEmailSender
{
    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(smtpOptions.Host))
        {
            throw new InvalidOperationException("SMTP host is not configured.");
        }

        using var message = new MailMessage(smtpOptions.From, to, subject, body);
        message.IsBodyHtml = false;

        using var client = new SmtpClient(smtpOptions.Host, smtpOptions.Port);
        client.EnableSsl = smtpOptions.EnableSsl;

        if (!string.IsNullOrWhiteSpace(smtpOptions.Username))
        {
            client.Credentials = new NetworkCredential(smtpOptions.Username, smtpOptions.Password);
        }

        logger.LogInformation(
            "Sending SMTP email to {Recipient} via {Host}:{Port}",
            to,
            smtpOptions.Host,
            smtpOptions.Port
        );

        await client.SendMailAsync(message, cancellationToken);
    }
}
