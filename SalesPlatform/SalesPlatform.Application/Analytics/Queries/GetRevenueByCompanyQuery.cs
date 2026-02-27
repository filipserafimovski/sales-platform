namespace SalesPlatform.Application.Analytics.Queries;

public record GetRevenueByCompanyQuery(
    DateTime StartDate,
    DateTime EndDate
);