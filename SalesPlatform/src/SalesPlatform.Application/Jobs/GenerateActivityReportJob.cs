using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public class GenerateActivityReportJob(
    ILogger<GenerateActivityReportJob> logger,
    IDispatcher dispatcher,
    IJobMetrics metrics,
    IDistributedLock distributedLock
) : IBackgroundJob
{
    public async Task ExecuteAsync(long employeeId, DateTime start, DateTime end)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        await using var handle = await distributedLock.TryAcquireAsync(
            DistributedLockKeys.ActivityReport(employeeId),
            TimeSpan.FromMinutes(10),
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                nameof(GenerateActivityReportJob),
                DistributedLockKeys.ActivityReport(employeeId)
            );

            return;
        }

        try
        {
            await dispatcher.Send(
                new GenerateActivityReportQuery(employeeId, start, end),
                cts.Token
            );

            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
