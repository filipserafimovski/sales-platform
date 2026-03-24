using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearExpiredNoCallListJob(IDispatcher dispatcher, IJobMetrics metrics)
    : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

        try
        {
            await dispatcher.Send(new RemoveExpiringNclCommand());
            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
