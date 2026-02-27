namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByIndustryQuery(
    DateTime StartDate,
    DateTime EndDate
);