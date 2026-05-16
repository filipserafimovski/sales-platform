using System.Globalization;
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
    IRepository repository,
    ActivityReportOptions options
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
            ActivityReportValidation.ValidateDateRange(query.StartDate, query.EndDate, options);

            var employee = await repository.Employees.GetById(query.EmployeeId, cancellationToken);
            var employeeName = employee?.Name ?? $"Employee {query.EmployeeId}";
            var reportTimeZone = TimeZoneHelpers.Resolve(query.TimeZone);

            var rows = await repository.Analytics.GetActivityReport(
                query.EmployeeId,
                query.StartDate,
                query.EndDate,
                cancellationToken
            );

            var fileName = GetFileName(
                employeeName,
                query.EmployeeId,
                query.StartDate,
                query.EndDate,
                reportTimeZone
            );
            var filePath = GetFilePath(query.ReportId, fileName, options);

            await WriteCsv(
                filePath,
                employeeName,
                query.EmployeeId,
                query.StartDate,
                query.EndDate,
                reportTimeZone,
                rows,
                cancellationToken
            );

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

    private static string GetFileName(
        string employeeName,
        long employeeId,
        DateTime startDate,
        DateTime endDate,
        TimeZoneInfo reportTimeZone
    )
    {
        var employeeSlug = ToFileNameSlug(employeeName);
        var startDateKey = TimeZoneHelpers.FormatDateKey(startDate, reportTimeZone);
        var endDateKey = TimeZoneHelpers.FormatDateKey(endDate, reportTimeZone);

        return $"activity-report-{employeeSlug}-{employeeId}-{startDateKey}-{endDateKey}.csv";
    }

    private static string GetFilePath(
        string reportId,
        string fileName,
        ActivityReportOptions options
    )
    {
        Directory.CreateDirectory(options.ReportsPath);

        var physicalFileName = $"{Path.GetFileNameWithoutExtension(fileName)}-{reportId}.csv";

        var filePath = Path.Combine(options.ReportsPath, physicalFileName);
        return filePath;
    }

    private static async Task WriteCsv(
        string path,
        string employeeName,
        long employeeId,
        DateTime startDate,
        DateTime endDate,
        TimeZoneInfo reportTimeZone,
        IReadOnlyList<ActivityRow> rows,
        CancellationToken cancellationToken
    )
    {
        var sb = new StringBuilder();

        WriteHeader(sb, employeeName, employeeId, startDate, endDate, reportTimeZone);
        WriteContent(sb, rows, reportTimeZone);

        await File.WriteAllTextAsync(path, sb.ToString(), cancellationToken);
    }

    private static void WriteHeader(
        StringBuilder sb,
        string employeeName,
        long employeeId,
        DateTime startDate,
        DateTime endDate,
        TimeZoneInfo reportTimeZone
    )
    {
        sb.AppendLine("ReportEmployee,ReportEmployeeId,StartDate,EndDate,ReportTimeZone");
        sb.AppendLine(
            string.Join(
                ',',
                EscapeCsv(employeeName),
                EscapeCsv(employeeId.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(TimeZoneHelpers.FormatDate(startDate, reportTimeZone)),
                EscapeCsv(TimeZoneHelpers.FormatDate(endDate, reportTimeZone)),
                EscapeCsv(reportTimeZone.Id)
            )
        );
        sb.AppendLine();
        sb.AppendLine("ActivityDateTimeLocal,ActivityType,LeadName,LeadEmail");
    }

    private static void WriteContent(
        StringBuilder sb,
        IReadOnlyList<ActivityRow> rows,
        TimeZoneInfo reportTimeZone
    )
    {
        foreach (var row in rows)
        {
            sb.AppendLine(
                string.Join(
                    ',',
                    EscapeCsv(TimeZoneHelpers.FormatDateTime(row.DateTime, reportTimeZone)),
                    EscapeCsv(row.ActivityType),
                    EscapeCsv(row.LeadName),
                    EscapeCsv(row.LeadEmail)
                )
            );
        }
    }

    private static string ToFileNameSlug(string employeeName)
    {
        var slug = new StringBuilder();
        var previousWasSeparator = false;

        foreach (var character in employeeName.Trim().ToLowerInvariant())
        {
            if (IsAsciiLetterOrDigit(character))
            {
                slug.Append(character);
                previousWasSeparator = false;
                continue;
            }

            if (previousWasSeparator)
            {
                continue;
            }

            slug.Append('-');
            previousWasSeparator = true;
        }

        var result = slug.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(result) ? "employee" : result;
    }

    private static bool IsAsciiLetterOrDigit(char value) =>
        value is >= 'a' and <= 'z' or >= '0' and <= '9';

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
