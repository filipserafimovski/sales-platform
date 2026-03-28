using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearInactiveLeadsJob(
    ILogger<ClearInactiveLeadsJob> logger,
    IDispatcher dispatcher,
    IJobMetrics metrics,
    IDistributedLock distributedLock
) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

        var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        await using var handle = await distributedLock.TryAcquireAsync(
            DistributedLockKeys.ClearInactiveLeads,
            TimeSpan.FromMinutes(10),
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                nameof(ClearInactiveLeadsJob),
                DistributedLockKeys.ClearInactiveLeads
            );

            return;
        }

        try
        {
            await dispatcher.Send(new ClearInactiveLeadsCommand(), cts.Token);
            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
