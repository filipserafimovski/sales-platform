using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public sealed class CleanupActivityReportsJob(IDispatcher dispatcher, IJobExecutor jobExecutor)
    : IPlainBackgroundJob
{
    public Task ExecuteAsync() =>
        jobExecutor.ExecuteAsync(
            nameof(CleanupActivityReportsJob),
            DistributedLockKeys.CleanupActivityReports,
            ct => dispatcher.Send(new CleanupActivityReportsCommand(), ct)
        );
}
