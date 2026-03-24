using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Commands;

namespace SalesPlatform.Application.Jobs;

public class UpdateLeaderboardJob(IDispatcher dispatcher, IJobMetrics metrics) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        metrics.JobEnqueued();

        try
        {
            await dispatcher.Send(new UpdateLeaderboardCommand());
            metrics.JobSucceeded();
        }
        catch
        {
            metrics.JobFailed();
            throw;
        }
    }
}
