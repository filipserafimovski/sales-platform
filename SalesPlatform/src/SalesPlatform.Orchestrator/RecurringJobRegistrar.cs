using Hangfire;
using SalesPlatform.Application.Jobs;
using SalesPlatform.Infrastructure.ReviewerProvisioning.Jobs;

namespace SalesPlatform.Orchestrator;

public static class RecurringJobRegistrar
{
    public static void Register(IRecurringJobManager jobs)
    {
        jobs.AddOrUpdate<ClearExpiredNoCallListJob>(
            "clear-expired-no-call-list",
            job => job.ExecuteAsync(),
            Cron.Daily
        );

        jobs.AddOrUpdate<ClearInactiveLeadsJob>(
            "clear-inactive-leads",
            job => job.ExecuteAsync(),
            Cron.Daily
        );

        jobs.AddOrUpdate<GenerateMonthlySummaryJob>(
            "generate-monthly-summary",
            job => job.ExecuteAsync(),
            Cron.Monthly(1, 2) // At 02:00 on the 1st of every month
        );

        jobs.AddOrUpdate<UpdateLeaderboardJob>(
            "update-quarterly-leaderboard",
            job => job.ExecuteAsync(),
            Cron.Daily
        );

        jobs.AddOrUpdate<CleanupActivityReportsJob>(
            "cleanup-activity-reports",
            job => job.ExecuteAsync(),
            Cron.Daily
        );

        jobs.AddOrUpdate<CleanupExpiredReviewerSessionsJob>(
            "cleanup-expired-reviewer-sessions",
            job => job.ExecuteAsync(),
            "*/5 * * * *"
        );
    }
}
