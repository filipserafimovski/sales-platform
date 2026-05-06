using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Commands;

namespace SalesPlatform.Application.Analytics.Handlers;

public sealed class CleanupActivityReportsHandler(
    ILogger<CleanupActivityReportsHandler> logger,
    IRepository repository,
    ActivityReportOptions options
) : ICommandHandler<CleanupActivityReportsCommand>
{
    public async Task Handle(CleanupActivityReportsCommand _, CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddDays(-options.RetentionDays);
        var reportsRoot = Path.GetFullPath(options.ReportsPath);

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

        var deletedRows = await repository.Analytics.HardDeleteActivityReports(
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
