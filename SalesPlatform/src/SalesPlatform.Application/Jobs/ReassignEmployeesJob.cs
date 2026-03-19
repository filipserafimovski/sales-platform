using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Commands;

namespace SalesPlatform.Application.Jobs;

public class ReassignEmployeesJob(IDispatcher dispatcher) : IBackgroundJob
{
    public async Task ExecuteAsync(long fromManagerId, long toManagerId)
    {
        await dispatcher.Send(new ReassignEmployeesCommand(fromManagerId, toManagerId));
    }
}
