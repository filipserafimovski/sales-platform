using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetHighestGrossingProductsHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<
        GetHighestGrossingProductsQuery,
        IReadOnlyList<HighestGrossingProductDto>
    >
{
    public async Task<IReadOnlyList<HighestGrossingProductDto>> Handle(
        GetHighestGrossingProductsQuery query
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        return await repo.GetHighestGrossingProducts(
            query.Limit,
            query.StartDate,query.EndDate
        );
    }
}