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

        var monthlyLeadsTask = repo.GetMonthlyLoggedLeads(start, end, cancellationToken);
        var dailyLeadsTask = repo.GetDailyLoggedLeads(start, end, cancellationToken);
        var revenueCompanyTask = repo.GetRevenueByCompany(start, end, cancellationToken);
        var revenueIndustryTask = repo.GetRevenueByIndustry(start, end, cancellationToken);
        var revenueManagerTask = repo.GetRevenueBySalesManager(start, end, cancellationToken);
        var revenueRepTask = repo.GetRevenueBySalesRep(start, end, cancellationToken);
        var topProductsTask = repo.GetHighestGrossingProducts(10, start, end, cancellationToken);

        await Task.WhenAll(
            monthlyLeadsTask,
            dailyLeadsTask,
            revenueCompanyTask,
            revenueIndustryTask,
            revenueManagerTask,
            revenueRepTask,
            topProductsTask
        );

        return new MonthlySummary(
            query.Year,
            query.Month,
            monthlyLeadsTask.Result,
            dailyLeadsTask.Result,
            revenueCompanyTask.Result,
            revenueIndustryTask.Result,
            revenueManagerTask.Result,
            revenueRepTask.Result,
            topProductsTask.Result
        );
    }
}
