using SalesPlatform.Application.Common;

namespace SalesPlatform.Infrastructure.Configuration;

public sealed class SmtpOptions
{
    public required string Host { get; init; }
    public int Port { get; init; }
    public required string From { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public bool EnableSsl { get; init; }

    public static SmtpOptions FromEnvironment()
    {
        return new SmtpOptions
        {
            Host = EnvironmentSettings.GetString("SALESPLATFORM_SMTP_HOST", ""),
            Port = EnvironmentSettings.GetInt("SALESPLATFORM_SMTP_PORT", 25, minValue: 1),
            From = EnvironmentSettings.GetString(
                "SALESPLATFORM_SMTP_FROM",
                "noreply@sales-platform.test"
            ),
            Username = Environment.GetEnvironmentVariable("SALESPLATFORM_SMTP_USERNAME")?.Trim(),
            Password = Environment.GetEnvironmentVariable("SALESPLATFORM_SMTP_PASSWORD"),
            EnableSsl = EnvironmentSettings.GetBool("SALESPLATFORM_SMTP_ENABLE_SSL"),
        };
    }
}
