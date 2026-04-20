using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Application.NoCallList.Queries;

namespace SalesPlatform.Application.NoCallList.Handlers;

public sealed class GetNoCallListHandler(
    ILogger<CheckContactNoCallHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    ICache cache
) : IQueryHandler<GetNoCallListQuery, PagedResult<NoCallListEntryDto>>
{
    public async Task<PagedResult<NoCallListEntryDto>> Handle(
        GetNoCallListQuery query,
        CancellationToken cancellationToken
    )
    {
        logger.LogInformation(
            "Employee {EmployeeId} just retrieved the No-Call-List",
            currentUser.EmployeeId
        );

        return await cache.GetOrSetAsync(
            $"{CacheKeys.NoCallList}:p:{query.Page}:s:{query.PageSize}",
            async () =>
                await repository.NoCallList.GetAll(query.Page, query.PageSize, cancellationToken),
            TimeSpan.FromHours(1),
            cancellationToken
        );
    }
}
