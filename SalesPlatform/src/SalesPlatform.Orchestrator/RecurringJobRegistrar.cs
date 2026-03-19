using Hangfire;
using SalesPlatform.Application.Jobs;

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
    }
}
