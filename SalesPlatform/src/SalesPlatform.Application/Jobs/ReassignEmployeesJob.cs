using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Common.Locking;
using SalesPlatform.Application.Employees.Commands;

namespace SalesPlatform.Application.Jobs;

public class ReassignEmployeesJob(IDispatcher dispatcher, IJobExecutor jobExecutor) : IBackgroundJob
{
    public Task ExecuteAsync(long fromManagerId, long toManagerId) =>
        jobExecutor.ExecuteAsync(
            nameof(ReassignEmployeesJob),
            DistributedLockKeys.ReassignEmployees(fromManagerId, toManagerId),
            ct => dispatcher.Send(new ReassignEmployeesCommand(fromManagerId, toManagerId), ct)
        );
}
