using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearExpiredNoCallListJob(
    ILogger<ClearExpiredNoCallListJob> logger,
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
            DistributedLockKeys.ClearExpiredNcl,
            TimeSpan.FromMinutes(10),
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                nameof(ClearExpiredNoCallListJob),
                DistributedLockKeys.ClearExpiredNcl
            );

            return;
        }

        try
        {
            await dispatcher.Send(new RemoveExpiringNclCommand(), cts.Token);
            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
