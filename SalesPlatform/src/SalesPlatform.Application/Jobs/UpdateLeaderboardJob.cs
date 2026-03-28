using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public class UpdateLeaderboardJob(IDispatcher dispatcher, IJobExecutor jobExecutor)
    : IPlainBackgroundJob
{
    public Task ExecuteAsync() =>
        jobExecutor.ExecuteAsync(
            nameof(UpdateLeaderboardJob),
            DistributedLockKeys.LeaderboardUpdate,
            ct => dispatcher.Send(new UpdateLeaderboardCommand(), ct)
        );
}
