using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlySummaryHandler(
    ILogger<GetMonthlySummaryHandler> logger,
    ICurrentUser currentUser,
    IAnalyticsRepository repo
) : IQueryHandler<GetMonthlySummaryQuery, MonthlySummary>
{
    public async Task<MonthlySummary> Handle(
        GetMonthlySummaryQuery query,
        CancellationToken cancellationToken
    )
    {
        AnalyticsGuards.EnsureCanAccessGlobalAnalytics(currentUser);

        AnalyticsValidator.EnsureMonthIsClosed(query.Year, query.Month);

        var start = new DateTime(query.Year, query.Month, 1);
        var end = start.AddMonths(1);

        logger.LogInformation(
            "Employee {EmployeeId} fetching monthly summary for {Year}-{Month}",
            currentUser.EmployeeId,
            query.Year,
            query.Month
        );

        var monthlyLoggedLeads = await repo.GetMonthlyLoggedLeads(start, end, cancellationToken);
        var dailyLoggedLeads = await repo.GetDailyLoggedLeads(start, end, cancellationToken);
        var revenueByCompany = await repo.GetRevenueByCompany(start, end, cancellationToken);
        var revenueByIndustry = await repo.GetRevenueByIndustry(start, end, cancellationToken);
        var revenueByManager = await repo.GetRevenueBySalesManager(start, end, cancellationToken);
        var revenueBySalesRep = await repo.GetRevenueBySalesRep(start, end, cancellationToken);
        var highestGrossingProducts = await repo.GetHighestGrossingProducts(
            10,
            start,
            end,
            cancellationToken
        );

        return new MonthlySummary(
            query.Year,
            query.Month,
            monthlyLoggedLeads,
            dailyLoggedLeads,
            revenueByCompany,
            revenueByIndustry,
            revenueByManager,
            revenueBySalesRep,
            highestGrossingProducts
        );
    }
}
