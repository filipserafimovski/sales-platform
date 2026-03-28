using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public class GenerateMonthlySummaryJob(
    IDispatcher dispatcher,
    IRepository repository,
    ILogger<GenerateMonthlySummaryJob> logger,
    IJobExecutor jobExecutor
) : IPlainBackgroundJob
{
    public Task ExecuteAsync() =>
        jobExecutor.ExecuteAsync(
            nameof(GenerateMonthlySummaryJob),
            DistributedLockKeys.MonthlySummary,
            async ct =>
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
                    ct
                );

                var payload = JsonSerializer.Serialize(summary);

                await repository.Analytics.InsertMonthlySummary(
                    lastMonth.Year,
                    lastMonth.Month,
                    payload,
                    ct
                );
            }
        );
}
