using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Jobs;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class RequestActivityReportHandler(
    ILogger<RequestActivityReportHandler> logger,
    ICurrentUser currentUser,
    IRepository repository,
    IBackgroundJobScheduler scheduler
) : ICommandHandler<RequestActivityReportCommand, string>
{
    public async Task<string> Handle(
        RequestActivityReportCommand command,
        CancellationToken cancellationToken
    )
    {
        await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
            currentUser,
            command.EmployeeId,
            repository.Employees.IsManagedBy,
            cancellationToken
        );

        if (command.StartDate >= command.EndDate)
        {
            throw new ValidationException("Invalid date range.");
        }

        var maxRangeDays = EnvironmentSettings.GetInt("SALESPLATFORM_ACTIVITY_REPORT_MAX_DAYS", 31);
        if ((command.EndDate - command.StartDate).TotalDays > maxRangeDays)
        {
            throw new ValidationException(
                $"Activity reports cannot span more than {maxRangeDays} days."
            );
        }

        var maxActiveRequests = EnvironmentSettings.GetInt(
            "SALESPLATFORM_ACTIVITY_REPORT_MAX_ACTIVE_REQUESTS_PER_USER",
            3
        );
        var activeRequests = await repository.Analytics.CountActiveActivityReports(
            currentUser.EmployeeId,
            cancellationToken
        );
        if (activeRequests >= maxActiveRequests)
        {
            throw new BusinessRuleException(
                $"You already have {activeRequests} active activity report request(s)."
            );
        }

        var reportId = Guid.NewGuid().ToString("D");

        await repository.Analytics.CreateActivityReportEntry(
            reportId,
            command.EmployeeId,
            currentUser.EmployeeId,
            command.StartDate,
            command.EndDate,
            cancellationToken
        );

        scheduler.Enqueue<GenerateActivityReportJob>(job =>
            job.ExecuteAsync(reportId, command.EmployeeId, command.StartDate, command.EndDate)
        );

        logger.LogInformation(
            "Activity report {ReportId} queued for employee {EmployeeId} by requester {RequesterId}",
            reportId,
            command.EmployeeId,
            currentUser.EmployeeId
        );

        return reportId;
    }
}
