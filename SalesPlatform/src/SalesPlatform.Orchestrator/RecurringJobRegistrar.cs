using Hangfire;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.Orchestrator;

public static class RecurringJobRegistrar
{
    public static void Register(IRecurringJobManager jobs)
    {
        // Example daily job
        jobs.AddOrUpdate<ClearExpiredNoCallListJob>(
            "clear-expired-no-call-list",
            job => job.ExecuteAsync(),
            Cron.Daily
        );

        // Add more recurring jobs here
        // e.g., jobs.AddOrUpdate<AnotherJob>("job-id", job => job.ExecuteAsync(), Cron.Weekly);
    }
}
