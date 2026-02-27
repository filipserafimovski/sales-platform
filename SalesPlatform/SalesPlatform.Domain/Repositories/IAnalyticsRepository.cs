using SalesPlatform.Application.Analytics.DTOs;

namespace SalesPlatform.Domain.Repositories;

public interface IAnalyticsRepository
{
    Task<IReadOnlyList<HighestGrossingProductDto>> GetHighestGrossingProducts(
        int limit,
        DateTime startDate,
        DateTime endDate
    );

    Task<IReadOnlyList<RevenueBySalesRepDto>> GetRevenueBySalesRep(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<IReadOnlyList<RevenueBySalesManagerDto>> GetRevenueBySalesManager(
        DateTime startDate,
        DateTime endDate,
        long? salesManagerId = null
    );

    Task<IReadOnlyList<RevenueByCompanyDto>> GetRevenueByCompany(
        DateTime startDate,
        DateTime endDate
    );

    Task<IReadOnlyList<RevenueByIndustryDto>> GetRevenueByIndustry(
        DateTime startDate,
        DateTime endDate
    );

    Task<IReadOnlyList<DailyLoggedLeadsDto>> GetDailyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<IReadOnlyList<MonthlyLoggedLeadsDto>> GetMonthlyLoggedLeads(
        DateTime startDate,
        DateTime endDate,
        long? salesRepId = null
    );

    Task<decimal?> GetAverageFollowUpsUntilDecision();
}