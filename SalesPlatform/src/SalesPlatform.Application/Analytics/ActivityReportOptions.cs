using SalesPlatform.Application.Common;

namespace SalesPlatform.Application.Analytics;

public sealed class ActivityReportOptions
{
    public required string ReportsPath { get; init; }
    public int MaxRangeDays { get; init; }
    public int MaxActiveRequestsPerUser { get; init; }
    public int RetentionDays { get; init; }

    public static ActivityReportOptions FromEnvironment()
    {
        return new ActivityReportOptions
        {
            ReportsPath =
                Environment.GetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH")
                ?? Path.Combine(AppContext.BaseDirectory, "reports"),
            MaxRangeDays = EnvironmentSettings.GetInt("SALESPLATFORM_ACTIVITY_REPORT_MAX_DAYS", 31),
            MaxActiveRequestsPerUser = EnvironmentSettings.GetInt(
                "SALESPLATFORM_ACTIVITY_REPORT_MAX_ACTIVE_REQUESTS_PER_USER",
                3
            ),
            RetentionDays = EnvironmentSettings.GetInt("SALESPLATFORM_REPORT_RETENTION_DAYS", 7),
        };
    }
}
