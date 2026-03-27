using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class CheckCompanyNoCallHandler(
    ILogger<CheckCompanyNoCallHandler> logger,
    IRepository repository
) : IQueryHandler<CheckCompanyNoCallQuery, bool>
{
    public async Task<bool> Handle(
        CheckCompanyNoCallQuery query,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Checking whether Company {CompanyId} is on No-Call-List",
            query.CompanyId
        );

        return await repository.NoCallList.IsCompanyBlocked(query.CompanyId, cancellationToken);
    }
}
