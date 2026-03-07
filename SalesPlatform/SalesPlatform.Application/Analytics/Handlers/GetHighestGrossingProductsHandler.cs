using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetHighestGrossingProductsHandler(
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<
        GetHighestGrossingProductsQuery,
        IReadOnlyList<HighestGrossingProduct>
    >
{
    public async Task<IReadOnlyList<HighestGrossingProduct>> Handle(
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