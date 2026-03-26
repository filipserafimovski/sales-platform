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

        var monthlyLoggedLeadsTask = repo.GetMonthlyLoggedLeads(start, end, cancellationToken);
        var dailyLoggedLeadsTask = repo.GetDailyLoggedLeads(start, end, cancellationToken);
        var revenueByCompanyTask = repo.GetRevenueByCompany(start, end, cancellationToken);
        var revenueByIndustryTask = repo.GetRevenueByIndustry(start, end, cancellationToken);
        var revenueByManagerTask = repo.GetRevenueBySalesManager(start, end, cancellationToken);
        var revenueBySalesRepTask = repo.GetRevenueBySalesRep(start, end, cancellationToken);
        var highestGrossingProductsTask = repo.GetHighestGrossingProducts(
            10,
            start,
            end,
            cancellationToken
        );

        await Task.WhenAll(
            monthlyLoggedLeadsTask,
            dailyLoggedLeadsTask,
            revenueByCompanyTask,
            revenueByIndustryTask,
            revenueByManagerTask,
            revenueBySalesRepTask,
            highestGrossingProductsTask
        );

        return new MonthlySummary(
            query.Year,
            query.Month,
            monthlyLoggedLeadsTask.Result,
            dailyLoggedLeadsTask.Result,
            revenueByCompanyTask.Result,
            revenueByIndustryTask.Result,
            revenueByManagerTask.Result,
            revenueBySalesRepTask.Result,
            highestGrossingProductsTask.Result
        );
    }
}
