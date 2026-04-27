using System.Security.Cryptography;
using System.Text;
using SalesPlatform.Application.Common;

namespace SalesPlatform.Infrastructure.ReviewerProvisioning.Configuration;

public sealed class ReviewerEnvironmentOptions
{
    public string? AdminConnectionString { get; init; }
    public string BrowserSessionCookieName { get; init; } = string.Empty;
    public int CleanupBatchSize { get; init; }
    public string DatabaseNamePrefix { get; init; } = string.Empty;
    public bool Enabled => !string.IsNullOrWhiteSpace(AdminConnectionString);
    public int PasswordBytes { get; init; }
    public TimeSpan SessionTtl { get; init; }
    public string TurnstileSecretKey { get; init; } = string.Empty;
    public string ToolsRootPath { get; init; } = string.Empty;

    public static ReviewerEnvironmentOptions FromEnvironment()
    {
        return new ReviewerEnvironmentOptions
        {
            AdminConnectionString = Environment
                .GetEnvironmentVariable("SALESPLATFORM_REVIEWER_ADMIN_CONNECTION")
                ?.Trim(),

            CleanupBatchSize = EnvironmentSettings.GetInt(
                "SALESPLATFORM_REVIEWER_CLEANUP_BATCH_SIZE",
                10
            ),

            BrowserSessionCookieName = EnvironmentSettings.GetString(
                "SALESPLATFORM_REVIEWER_BROWSER_SESSION_COOKIE",
                "salesplatform-reviewer-session"
            ),

            DatabaseNamePrefix = EnvironmentSettings.GetString(
                "SALESPLATFORM_REVIEWER_DATABASE_PREFIX",
                "sales_platform_tenant"
            ),

            PasswordBytes = EnvironmentSettings.GetInt("SALESPLATFORM_REVIEWER_PASSWORD_BYTES", 16),

            SessionTtl = TimeSpan.FromMinutes(
                EnvironmentSettings.GetInt("SALESPLATFORM_REVIEWER_TTL_MINUTES", 60)
            ),

            TurnstileSecretKey = EnvironmentSettings.GetString(
                "SALESPLATFORM_TURNSTILE_SECRET_KEY",
                string.Empty
            ),

            ToolsRootPath = EnvironmentSettings.GetString(
                "SALESPLATFORM_REVIEWER_TOOLS_ROOT",
                ResolveDefaultToolsRoot()
            ),
        };
    }

    public string BuildDatabaseName(string sessionId)
    {
        var suffix = sessionId[..Math.Min(12, sessionId.Length)].ToLowerInvariant();
        return $"{DatabaseNamePrefix}_{suffix}";
    }

    public static string BuildRedisNamespace(string sessionId) =>
        $"tenant:{sessionId.ToLowerInvariant()}";

    public string GeneratePassword()
    {
        var bytes = new byte[PasswordBytes];
        RandomNumberGenerator.Fill(bytes);

        return Convert
            .ToBase64String(bytes)
            .Replace("+", "A", StringComparison.Ordinal)
            .Replace("/", "B", StringComparison.Ordinal)
            .Replace("=", "9", StringComparison.Ordinal);
    }

    public static string BuildBrowserSessionIdHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string ResolveDefaultToolsRoot()
    {
        var fallback = Path.Combine(AppContext.BaseDirectory, "tools");
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "SalesPlatform.slnx")))
            {
                return Path.Combine(current.FullName, "tools");
            }

            current = current.Parent;
        }

        return fallback;
    }
}
