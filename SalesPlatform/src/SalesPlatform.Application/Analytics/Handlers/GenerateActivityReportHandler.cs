using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GenerateActivityReportHandler(
    ILogger<GenerateActivityReportHandler> logger,
    ICurrentUser currentUser,
    IRepository repository
) : IQueryHandler<GenerateActivityReportQuery, string>
{
    public async Task<string> Handle(
        GenerateActivityReportQuery query,
        CancellationToken cancellationToken
    )
    {
        await AnalyticsGuards.EnsureCanAccessEmployeeAnalytics(
            currentUser,
            query.EmployeeId,
            repository.Employees.IsManagedBy,
            cancellationToken
        );

        if (query.StartDate >= query.EndDate)
        {
            throw new ValidationException("Invalid date range.");
        }

        var rows = await repository.Analytics.GetActivityReport(
            query.EmployeeId,
            query.StartDate,
            query.EndDate,
            cancellationToken
        );

        var filePath = GetFilePath(query.EmployeeId);

        await WriteCsv(filePath, rows, cancellationToken);

        logger.LogInformation(
            "Activity report generated for employee {EmployeeId} from {Start} to {End}",
            query.EmployeeId,
            query.StartDate,
            query.EndDate
        );

        return filePath;
    }

    private static string GetFilePath(long employeeId)
    {
        var reportsRoot =
            Environment.GetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH")
            ?? Path.Combine(AppContext.BaseDirectory, "reports");

        Directory.CreateDirectory(reportsRoot);

        var fileName = $"activity-report-{employeeId}-{DateTime.UtcNow:HHmmss}.csv";

        var filePath = Path.Combine(reportsRoot, fileName);
        return filePath;
    }

    private static async Task WriteCsv(
        string path,
        IReadOnlyList<ActivityRow> rows,
        CancellationToken cancellationToken
    )
    {
        var sb = new StringBuilder();

        sb.AppendLine("DateTime,ActivityType,LeadName,LeadEmail");

        foreach (var r in rows)
        {
            sb.AppendLine($"{r.DateTime:O},{r.ActivityType},{r.LeadName},{r.LeadEmail}");
        }

        await File.WriteAllTextAsync(path, sb.ToString(), cancellationToken);
    }
}
