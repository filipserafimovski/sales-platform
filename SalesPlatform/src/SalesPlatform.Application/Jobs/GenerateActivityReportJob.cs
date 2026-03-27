using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Application.Jobs;

public class GenerateActivityReportJob(IDispatcher dispatcher, IJobMetrics metrics) : IBackgroundJob
{
    public async Task ExecuteAsync(long employeeId, DateTime start, DateTime end)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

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
