using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Analytics;

[TestFixture]
public class ActivityReportMaintenanceHandlerTests
{
    private string _reportsDirectory = null!;

    [SetUp]
    public void SetUp()
    {
        _reportsDirectory = Path.Combine(
            Path.GetTempPath(),
            $"sales-platform-tests-{Guid.NewGuid():N}"
        );
        Directory.CreateDirectory(_reportsDirectory);
        Environment.SetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH", _reportsDirectory);
        Environment.SetEnvironmentVariable("SALESPLATFORM_REPORT_RETENTION_DAYS", "7");
    }

    [TearDown]
    public void TearDown()
    {
        Environment.SetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH", null);
        Environment.SetEnvironmentVariable("SALESPLATFORM_REPORT_RETENTION_DAYS", null);

        if (Directory.Exists(_reportsDirectory))
        {
            Directory.Delete(_reportsDirectory, recursive: true);
        }
    }

    [Test]
    public async Task CleanupActivityReports_RemovesExpiredFiles_AndDeletesRows()
    {
        var reportPath = Path.Combine(_reportsDirectory, "report.csv");
        await File.WriteAllTextAsync(reportPath, "header");

        var expiredReport = new ActivityReportRecord(
            "report-1",
            1,
            null,
            1,
            DateTime.UtcNow.AddDays(-10),
            DateTime.UtcNow.AddDays(-9),
            ActivityReportStatus.Completed,
            reportPath,
            "report.csv",
            null,
            DateTime.UtcNow.AddDays(-10),
            DateTime.UtcNow.AddDays(-8)
        );

        var analyticsRepo = new Mock<IAnalyticsRepository>();
        analyticsRepo
            .Setup(x =>
                x.GetCompletedActivityReportsBefore(It.IsAny<DateTime>(), CancellationToken.None)
            )
            .ReturnsAsync([expiredReport]);
        analyticsRepo
            .Setup(x =>
                x.HardDeleteActivityReports(It.IsAny<IEnumerable<string>>(), CancellationToken.None)
            )
            .ReturnsAsync(1);

        var repository = new Mock<IRepository>();
        repository.SetupGet(x => x.Analytics).Returns(analyticsRepo.Object);

        var handler = new CleanupActivityReportsHandler(
            NullLogger<CleanupActivityReportsHandler>.Instance,
            repository.Object,
            new ActivityReportOptions
            {
                ReportsPath = _reportsDirectory,
                MaxRangeDays = 31,
                MaxActiveRequestsPerUser = 3,
                RetentionDays = 7,
            }
        );

        await handler.Handle(new CleanupActivityReportsCommand(), CancellationToken.None);

        Assert.That(File.Exists(reportPath), Is.False);
        analyticsRepo.Verify(
            x =>
                x.HardDeleteActivityReports(
                    It.Is<IEnumerable<string>>(ids => ids.Single() == "report-1"),
                    CancellationToken.None
                ),
            Times.Once
        );
    }
}
