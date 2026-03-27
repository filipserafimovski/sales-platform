using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GetMonthlySummaryHandler(
    ILogger<GetMonthlySummaryHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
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

        var monthlyLoggedLeadsTask = repository.Analytics.GetMonthlyLoggedLeads(
            start,
            end,
            cancellationToken
        );
        var dailyLoggedLeadsTask = repository.Analytics.GetDailyLoggedLeads(
            start,
            end,
            cancellationToken
        );
        var revenueByCompanyTask = repository.Analytics.GetRevenueByCompany(
            start,
            end,
            cancellationToken
        );
        var revenueByIndustryTask = repository.Analytics.GetRevenueByIndustry(
            start,
            end,
            cancellationToken
        );
        var revenueByManagerTask = repository.Analytics.GetRevenueBySalesManager(
            start,
            end,
            cancellationToken
        );
        var revenueBySalesRepTask = repository.Analytics.GetRevenueBySalesRep(
            start,
            end,
            cancellationToken
        );
        var highestGrossingProductsTask = repository.Analytics.GetHighestGrossingProducts(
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
