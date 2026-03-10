using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetRevenueBySalesManagerHandler(ICurrentUser currentUser, IAnalyticsRepository repo)
    : IQueryHandler<GetRevenueBySalesManagerQuery, IReadOnlyList<RevenueBySalesManager>>
{
    public async Task<IReadOnlyList<RevenueBySalesManager>> Handle(
        GetRevenueBySalesManagerQuery query
    )
    {
        if (query.SalesManagerId is not null)
        {
            AnalyticsGuards.EnsureCanAccessManagerAnalytics(
                currentUser,
                query.SalesManagerId.Value
            );
        }
        else
        {
            AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);
        }

        return await repo.GetRevenueBySalesManager(
            query.StartDate,
            query.EndDate,
            query.SalesManagerId
        );
    }
}
