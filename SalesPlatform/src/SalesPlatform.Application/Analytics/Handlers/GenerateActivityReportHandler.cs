using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Analytics;

namespace SalesPlatform.Application.Analytics.Handlers;

public class GenerateActivityReportHandler(
    ILogger<GenerateActivityReportHandler> logger,
    IRepository repository
) : IQueryHandler<GenerateActivityReportQuery, string>
{
    public async Task<string> Handle(
        GenerateActivityReportQuery query,
        CancellationToken cancellationToken
    )
    {
        await repository.Analytics.MarkActivityReportProcessing(query.ReportId, cancellationToken);

        try
        {
            if (query.StartDate >= query.EndDate)
            {
                throw new ValidationException("Invalid date range.");
            }

            var maxRangeDays = EnvironmentSettings.GetInt(
                "SALESPLATFORM_ACTIVITY_REPORT_MAX_DAYS",
                31
            );

            if ((query.EndDate - query.StartDate).TotalDays > maxRangeDays)
            {
                throw new ValidationException(
                    $"Activity reports cannot span more than {maxRangeDays} days."
                );
            }

            var rows = await repository.Analytics.GetActivityReport(
                query.EmployeeId,
                query.StartDate,
                query.EndDate,
                cancellationToken
            );

            var filePath = GetFilePath(query.EmployeeId, query.ReportId);
            var fileName = Path.GetFileName(filePath);

            await WriteCsv(filePath, rows, cancellationToken);

            await repository.Analytics.MarkActivityReportCompleted(
                query.ReportId,
                filePath,
                fileName,
                cancellationToken
            );

            logger.LogInformation(
                "Activity report {ReportId} generated for employee {EmployeeId} from {Start} to {End}",
                query.ReportId,
                query.EmployeeId,
                query.StartDate,
                query.EndDate
            );

            return filePath;
        }
        catch (Exception ex)
        {
            await repository.Analytics.MarkActivityReportFailed(
                query.ReportId,
                ex.Message,
                cancellationToken
            );

            throw;
        }
    }

    private static string GetFilePath(long employeeId, string reportId)
    {
        var reportsRoot =
            Environment.GetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH")
            ?? Path.Combine(AppContext.BaseDirectory, "reports");

        Directory.CreateDirectory(reportsRoot);

        var fileName = $"activity-report-{employeeId}-{reportId}.csv";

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

        foreach (var row in rows)
        {
            sb.AppendLine(
                string.Join(
                    ',',
                    EscapeCsv(row.DateTime.ToString("O")),
                    EscapeCsv(row.ActivityType),
                    EscapeCsv(row.LeadName),
                    EscapeCsv(row.LeadEmail)
                )
            );
        }

        await File.WriteAllTextAsync(path, sb.ToString(), cancellationToken);
    }

    private static string EscapeCsv(string? value)
    {
        var sanitized = value ?? string.Empty;
        if (sanitized.Length > 0 && "=+-@\t".Contains(sanitized[0]))
        {
            sanitized = $"'{sanitized}";
        }

        sanitized = sanitized.Replace("\"", "\"\"");
        return $"\"{sanitized}\"";
    }
}
