using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;

namespace SalesPlatform.Application.Jobs.Helpers;

public class JobExecutor(
    IDistributedLock distributedLock,
    IJobMetrics metrics,
    ILogger<JobExecutor> logger
) : IJobExecutor
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(10);

    public async Task ExecuteAsync(
        string jobName,
        string lockKey,
        Func<CancellationToken, Task> action,
        TimeSpan? timeout = null
    )
    {
        metrics.JobEnqueued();

        var effectiveTimeout = timeout ?? DefaultTimeout;
        using var cts = new CancellationTokenSource(effectiveTimeout);

        await using var handle = await distributedLock.TryAcquireAsync(
            lockKey,
            effectiveTimeout,
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                jobName,
                lockKey
            );
            return;
        }

        var startedAt = DateTime.UtcNow;

        try
        {
            await action(cts.Token);

            metrics.JobSucceeded();

            logger.LogInformation(
                "{JobName} succeeded in {ElapsedMs}ms",
                jobName,
                (DateTime.UtcNow - startedAt).TotalMilliseconds
            );
        }
        catch (Exception ex)
        {
            metrics.JobFailed();

            logger.LogError(
                ex,
                "{JobName} failed after {ElapsedMs}ms",
                jobName,
                (DateTime.UtcNow - startedAt).TotalMilliseconds
            );

            throw;
        }
    }
}
