using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class GetActivityReportByIdHandler(
    ILogger<GetActivityReportByIdHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GetActivityReportByIdQuery, ActivityReportRecord>
{
    public async Task<ActivityReportRecord> Handle(
        GetActivityReportByIdQuery query,
        CancellationToken cancellationToken
    )
    {
        var report = await repository.Analytics.GetActivityReportById(
            query.ReportId,
            cancellationToken
        );

        if (report is null)
        {
            throw new NotFoundException($"Activity report {query.ReportId} was not found.");
        }

        await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
            currentUser,
            report.EmployeeId,
            repository.Employees.IsManagedBy,
            cancellationToken
        );

        logger.LogInformation(
            "Employee {EmployeeId} fetched activity report {ReportId}",
            currentUser.EmployeeId,
            query.ReportId
        );

        return report;
    }
}
