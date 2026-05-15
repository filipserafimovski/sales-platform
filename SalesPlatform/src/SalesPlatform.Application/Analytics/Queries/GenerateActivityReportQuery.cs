using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Analytics.Queries;

public sealed record GenerateActivityReportQuery(
    string ReportId,
    long EmployeeId,
    DateTime StartDate,
    DateTime EndDate,
    string? TimeZone
) : IQuery<string>;
