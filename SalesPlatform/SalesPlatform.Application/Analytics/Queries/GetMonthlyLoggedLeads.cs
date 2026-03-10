using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Queries;

public record GetMonthlyLoggedLeadsQuery(
    DateTime StartDate,
    DateTime EndDate,
    long? SalesRepId = null
) : IQuery<IReadOnlyList<MonthlyLoggedLeads>>;
