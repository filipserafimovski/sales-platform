using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Notifications;
using SalesPlatform.Application.Common;

namespace SalesPlatform.Infrastructure.Notifications;

public sealed class SmtpEmailSender(ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken
    )
    {
        var host = EnvironmentSettings.GetString("SALESPLATFORM_SMTP_HOST", "");
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("SMTP host is not configured.");
        }

        var port = EnvironmentSettings.GetInt("SALESPLATFORM_SMTP_PORT", 25, minValue: 1);
        var from = EnvironmentSettings.GetString(
            "SALESPLATFORM_SMTP_FROM",
            "noreply@sales-platform.test"
        );
        var username = Environment.GetEnvironmentVariable("SALESPLATFORM_SMTP_USERNAME")?.Trim();
        var password = Environment.GetEnvironmentVariable("SALESPLATFORM_SMTP_PASSWORD");
        var enableSsl = EnvironmentSettings.GetBool("SALESPLATFORM_SMTP_ENABLE_SSL", false);

        using var message = new MailMessage(from, to, subject, body);
        message.IsBodyHtml = false;

        using var client = new SmtpClient(host, port);
        client.EnableSsl = enableSsl;

        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }

        logger.LogInformation(
            "Sending SMTP email to {Recipient} via {Host}:{Port}",
            to,
            host,
            port
        );

        await client.SendMailAsync(message, cancellationToken);
    }
}
