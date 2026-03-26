using System.Text.Json;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Jobs;

public class GenerateMonthlySummaryJob(
    ILogger<GenerateMonthlySummaryJob> logger,
    IJobMetrics metrics,
    IDispatcher dispatcher,
    IRepository repository
) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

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
                new GetMonthlySummaryQuery(lastMonth.Year, lastMonth.Month)
            );

            var payload = JsonSerializer.Serialize(summary);

            var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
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
