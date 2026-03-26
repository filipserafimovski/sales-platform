using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Application.Repositories;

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
