using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Commands;

namespace SalesPlatform.Application.Jobs;

public class ClearExpiredNoCallListJob(IDispatcher dispatcher) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        await dispatcher.Send(new RemoveExpiringNclCommand());
    }
}
