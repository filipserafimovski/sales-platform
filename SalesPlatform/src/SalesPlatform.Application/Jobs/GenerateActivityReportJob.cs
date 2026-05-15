using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Locking;

namespace SalesPlatform.Application.Jobs;

public class GenerateActivityReportJob(IDispatcher dispatcher, IJobExecutor jobExecutor)
    : IBackgroundJob
{
    public Task ExecuteAsync(
        string reportId,
        long employeeId,
        DateTime start,
        DateTime end,
        string? timeZone
    ) =>
        jobExecutor.ExecuteAsync(
            nameof(GenerateActivityReportJob),
            DistributedLockKeys.ActivityReport(employeeId),
            ct =>
                dispatcher.Send(
                    new GenerateActivityReportQuery(reportId, employeeId, start, end, timeZone),
                    ct
                )
        );
}
