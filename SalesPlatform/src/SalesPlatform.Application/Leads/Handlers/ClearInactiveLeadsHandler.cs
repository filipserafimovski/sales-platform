using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Leads.Commands;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Leads.Handlers;

public class ClearInactiveLeadsHandler(
    ILogger<ClearInactiveLeadsHandler> logger,
    IRepository repository
) : ICommandHandler<ClearInactiveLeadsCommand>
{
    public async Task Handle(ClearInactiveLeadsCommand _, CancellationToken cancellationToken)
    {
        var affected = await repository.Leads.ClearInactiveLeads(cancellationToken);

        logger.LogInformation("Cleared {Count} inactive leads", affected);
    }
}
