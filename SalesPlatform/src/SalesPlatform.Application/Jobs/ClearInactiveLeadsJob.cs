using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearInactiveLeadsJob(IDispatcher dispatcher, IJobMetrics metrics)
    : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

        try
        {
            await dispatcher.Send(new ClearInactiveLeadsCommand());
            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
