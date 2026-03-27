using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Observability;
using SalesPlatform.Application.Employees.Commands;

namespace SalesPlatform.Application.Jobs;

public class ReassignEmployeesJob(IDispatcher dispatcher, IJobMetrics metrics) : IBackgroundJob
{
    public async Task ExecuteAsync(long fromManagerId, long toManagerId)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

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
