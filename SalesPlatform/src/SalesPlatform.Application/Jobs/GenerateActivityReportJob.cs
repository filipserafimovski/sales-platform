using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Application.Jobs;

public class GenerateActivityReportJob(IDispatcher dispatcher) : IBackgroundJob
{
    public async Task ExecuteAsync(long employeeId, DateTime start, DateTime end)
    {
        await dispatcher.Send(new GenerateActivityReportQuery(employeeId, start, end));
    }
}
