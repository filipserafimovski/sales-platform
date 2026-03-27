using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GenerateActivityReportQuery(
    long EmployeeId,
    DateTime StartDate,
    DateTime EndDate
) : IQuery<string>;
