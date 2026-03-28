using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearInactiveLeadsJob(IDispatcher dispatcher, IJobExecutor jobExecutor)
    : IPlainBackgroundJob
{
    public Task ExecuteAsync() =>
        jobExecutor.ExecuteAsync(
            nameof(ClearInactiveLeadsJob),
            DistributedLockKeys.ClearInactiveLeads,
            ct => dispatcher.Send(new ClearInactiveLeadsCommand(), ct)
        );
}
