using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearInactiveLeadsJob(IDispatcher dispatcher) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        await dispatcher.Send(new ClearInactiveLeadsCommand());
    }
}
