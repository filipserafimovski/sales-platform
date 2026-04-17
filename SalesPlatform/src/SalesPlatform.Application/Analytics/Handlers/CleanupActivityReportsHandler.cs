using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Common;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class CleanupActivityReportsHandler(
    ILogger<CleanupActivityReportsHandler> logger,
    IRepository repository
) : ICommandHandler<CleanupActivityReportsCommand>
{
    public async Task Handle(CleanupActivityReportsCommand _, CancellationToken cancellationToken)
    {
        var retentionDays = EnvironmentSettings.GetInt("SALESPLATFORM_REPORT_RETENTION_DAYS", 7);
        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        var reportsRoot = Path.GetFullPath(
            Environment.GetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH")
                ?? Path.Combine(AppContext.BaseDirectory, "reports")
        );

        var expiredReports = await repository.Analytics.GetCompletedActivityReportsBefore(
            cutoff,
            cancellationToken
        );

        var deletedFiles = 0;
        foreach (var report in expiredReports)
        {
            if (!IsSafeReportFile(report.FilePath, reportsRoot))
            {
                continue;
            }

            try
            {
                File.Delete(Path.GetFullPath(report.FilePath!));
                deletedFiles++;
            }
            catch (FileNotFoundException)
            {
                // The metadata cleanup should still proceed if the file was already removed.
            }
        }

        var deletedRows = await repository.Analytics.DeleteActivityReports(
            expiredReports.Select(report => report.ReportId),
            cancellationToken
        );

        logger.LogInformation(
            "Activity report cleanup removed {DeletedRows} rows and {DeletedFiles} files older than {Cutoff}",
            deletedRows,
            deletedFiles,
            cutoff
        );
    }

    private static bool IsSafeReportFile(string? filePath, string reportsRoot)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        var fullPath = Path.GetFullPath(filePath);
        return fullPath.StartsWith(reportsRoot, StringComparison.Ordinal);
    }
}
