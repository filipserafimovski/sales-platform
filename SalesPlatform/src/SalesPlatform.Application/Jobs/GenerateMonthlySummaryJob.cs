using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Locking;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public class GenerateMonthlySummaryJob(
    ILogger<GenerateMonthlySummaryJob> logger,
    IJobMetrics metrics,
    IDispatcher dispatcher,
    IRepository repository,
    IDistributedLock distributedLock
) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

        var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        await using var handle = await distributedLock.TryAcquireAsync(
            DistributedLockKeys.MonthlySummary,
            TimeSpan.FromMinutes(10),
            cts.Token
        );

        if (handle is null)
        {
            logger.LogInformation(
                "Skipped {JobName} - could not acquire distributed lock {LockKey}",
                nameof(GenerateMonthlySummaryJob),
                DistributedLockKeys.MonthlySummary
            );

            return;
        }

        try
        {
            var now = DateTime.UtcNow;
            var lastMonth = now.AddMonths(-1);

            logger.LogInformation(
                "Generating monthly summary for {Year}-{Month}",
                lastMonth.Year,
                lastMonth.Month
            );

            var summary = await dispatcher.Send(
                new GetMonthlySummaryQuery(lastMonth.Year, lastMonth.Month),
                cts.Token
            );

            var payload = JsonSerializer.Serialize(summary);

            await repository.Analytics.InsertMonthlySummary(
                lastMonth.Year,
                lastMonth.Month,
                payload,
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
