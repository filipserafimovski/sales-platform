using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Analytics.Commands;

public sealed record RequestActivityReportCommand(
    long EmployeeId,
    DateTime StartDate,
    DateTime EndDate,
    string? TimeZone
) : ICommand<string>;
