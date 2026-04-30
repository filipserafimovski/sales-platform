using System.Text.Json.Serialization;
using Hangfire;
using Hangfire.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SalesPlatform.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class AutomationController(
    JobStorage jobStorage,
    ILogger<AutomationController> logger
) : ControllerBase
{
    [HttpGet("recurring")]
    public ActionResult<IReadOnlyList<AutomationJobDto>> GetRecurringJobs()
    {
        var recurringJobs = GetHangfireRecurringJobs();
        var now = DateTime.UtcNow;

        return Ok(
            AutomationCatalog
                .RecurringJobs.Select(job =>
                {
                    recurringJobs.TryGetValue(job.Id, out var hangfireJob);
                    return job with
                    {
                        Cron = hangfireJob?.Cron ?? job.Cron,
                        HangfireRegistered = hangfireJob is not null,
                        LastExecutionUtc = NormalizeUtc(hangfireJob?.LastExecution),
                        LastState = hangfireJob?.LastJobState,
                        NextExecutionUtc =
                            NormalizeUtc(hangfireJob?.NextExecution)
                            ?? ComputeNextExecutionUtc(job.Schedule, now),
                    };
                })
                .ToList()
        );
    }

    private Dictionary<string, RecurringJobDto> GetHangfireRecurringJobs()
    {
        try
        {
            using var connection = jobStorage.GetConnection();
            return connection
                .GetRecurringJobs()
                .ToDictionary(job => job.Id, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Unable to read Hangfire recurring jobs; using configured automation schedule."
            );
            return [];
        }
    }

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind == DateTimeKind.Utc
            ? value.Value
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }

    private static DateTime ComputeNextExecutionUtc(AutomationSchedule schedule, DateTime now)
    {
        if (schedule.IntervalMinutes.HasValue)
        {
            var interval = TimeSpan.FromMinutes(schedule.IntervalMinutes.Value);
            var ticks = ((now.Ticks / interval.Ticks) + 1) * interval.Ticks;
            return new DateTime(ticks, DateTimeKind.Utc);
        }

        if (schedule.Day.HasValue)
        {
            var candidate = new DateTime(
                now.Year,
                now.Month,
                schedule.Day.Value,
                schedule.Hour,
                schedule.Minute,
                0,
                DateTimeKind.Utc
            );

            return candidate > now ? candidate : candidate.AddMonths(1);
        }

        var dailyCandidate = new DateTime(
            now.Year,
            now.Month,
            now.Day,
            schedule.Hour,
            schedule.Minute,
            0,
            DateTimeKind.Utc
        );

        return dailyCandidate > now ? dailyCandidate : dailyCandidate.AddDays(1);
    }
}

public sealed record AutomationJobDto(
    string Id,
    string Title,
    string Kind,
    string Cadence,
    string Description,
    string Source,
    string Touches,
    string Cron,
    DateTime NextExecutionUtc = default,
    DateTime? LastExecutionUtc = null,
    string? LastState = null,
    bool HangfireRegistered = false
)
{
    [JsonIgnore]
    internal AutomationSchedule Schedule { get; init; } = new(0, 0);
}

internal sealed record AutomationSchedule(
    int Hour,
    int Minute,
    int? Day = null,
    int? IntervalMinutes = null
);

internal static class AutomationCatalog
{
    public static readonly IReadOnlyList<AutomationJobDto> RecurringJobs =
    [
        new(
            "clear-expired-no-call-list",
            "Clear expired no-call entries",
            "Compliance",
            "Daily",
            "Deletes expired temporary contact restrictions after their cooldown expires.",
            "ClearExpiredNoCallListJob",
            "sales_NoCallList",
            "0 0 * * *"
        ),
        new(
            "clear-inactive-leads",
            "Clear inactive leads",
            "Pipeline hygiene",
            "Daily",
            "Marks stale leads as Lost so inactive opportunities do not linger forever.",
            "ClearInactiveLeadsJob",
            "sales_Leads",
            "0 0 * * *"
        ),
        new(
            "generate-monthly-summary",
            "Generate monthly summary",
            "Analytics materialization",
            "Monthly on day 1 at 02:00",
            "Materializes the previous month into a stored analytics snapshot.",
            "GenerateMonthlySummaryJob",
            "analytics_MonthlySummaries",
            "0 2 1 * *"
        )
        {
            Schedule = new AutomationSchedule(2, 0, Day: 1),
        },
        new(
            "update-quarterly-leaderboard",
            "Update quarterly leaderboard",
            "Revenue analytics",
            "Daily",
            "Rebuilds quarterly sales rep rankings from order revenue.",
            "UpdateLeaderboardJob",
            "analytics_Leaderboard",
            "0 0 * * *"
        ),
        new(
            "cleanup-activity-reports",
            "Cleanup activity reports",
            "Report retention",
            "Daily",
            "Removes stale generated CSV report records and files.",
            "CleanupActivityReportsJob",
            "analytics_ActivityReports",
            "0 0 * * *"
        ),
        new(
            "cleanup-expired-reviewer-sessions",
            "Cleanup expired reviewer sessions",
            "Reviewer isolation",
            "Every 5 minutes",
            "Cleans expired reviewer databases, session state, and tenant-scoped Redis keys.",
            "CleanupExpiredReviewerSessionsJob",
            "Reviewer tenant databases and Redis namespaces",
            "*/5 * * * *"
        )
        {
            Schedule = new AutomationSchedule(0, 0, IntervalMinutes: 5),
        },
    ];
}
