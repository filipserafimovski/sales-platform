using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.Employees.Commands;

namespace SalesPlatform.Application.Jobs;

public class ReassignEmployeesJob(
    ILogger<ReassignEmployeesJob> logger,
    IDispatcher dispatcher,
    IJobMetrics metrics,
    IDistributedLock distributedLock
) : IBackgroundJob
{
    public async Task ExecuteAsync(long fromManagerId, long toManagerId)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        await using var handle = await distributedLock.TryAcquireAsync(
            DistributedLockKeys.ReassignEmployees(fromManagerId, toManagerId),
            TimeSpan.FromMinutes(10),
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                nameof(ReassignEmployeesJob),
                DistributedLockKeys.ReassignEmployees(fromManagerId, toManagerId)
            );

            return;
        }

        try
        {
            await dispatcher.Send(
                new ReassignEmployeesCommand(fromManagerId, toManagerId),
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
