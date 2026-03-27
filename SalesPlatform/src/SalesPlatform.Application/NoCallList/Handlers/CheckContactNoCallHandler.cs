using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckContactNoCallHandler(
    ILogger<CheckContactNoCallHandler> logger,
    IRepository repository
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

        return await repository.NoCallList.IsContactBlocked(query.ContactId, cancellationToken);
    }
}
