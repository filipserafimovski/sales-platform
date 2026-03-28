using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearExpiredNoCallListJob(IDispatcher dispatcher, IJobExecutor jobExecutor)
    : IPlainBackgroundJob
{
    public Task ExecuteAsync() =>
        jobExecutor.ExecuteAsync(
            nameof(ClearExpiredNoCallListJob),
            DistributedLockKeys.ClearExpiredNcl,
            ct => dispatcher.Send(new RemoveExpiringNclCommand(), ct)
        );
}
