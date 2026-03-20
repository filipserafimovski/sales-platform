using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckContactNoCallHandler(
    ILogger<CheckContactNoCallHandler> logger,
    INoCallListRepository repo
) : IQueryHandler<CheckContactNoCallQuery, bool>
{
    public async Task<bool> Handle(
        CheckContactNoCallQuery query,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Checking whether Contact {ContactId} is on No-Call-List",
            query.ContactId
        );

        return await repo.IsContactBlocked(query.ContactId, cancellationToken);
    }
}
