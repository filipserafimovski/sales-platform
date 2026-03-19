using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Commands;

namespace SalesPlatform.Application.Jobs;

public class UpdateLeaderboardJob(IDispatcher dispatcher) : IPlainBackgroundJob
{
    public async Task ExecuteAsync()
    {
        await dispatcher.Send(new UpdateLeaderboardCommand());
    }
}
