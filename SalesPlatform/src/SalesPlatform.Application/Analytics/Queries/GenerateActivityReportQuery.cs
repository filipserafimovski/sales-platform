using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GenerateActivityReportQuery(
    long EmployeeId,
    DateTime StartDate,
    DateTime EndDate
) : IQuery<string>;
