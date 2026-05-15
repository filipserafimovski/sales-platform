using Microsoft.Extensions.Logging.Abstractions;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data.Repositories;
using SalesPlatform.Integration.Tests.Workflows;

namespace SalesPlatform.Integration.Tests.Analytics
{
    [TestFixture]
    [NonParallelizable]
    public class ActivityReportWorkflowTests : Helpers.BaseIntegrationTest
    {
        private Repository _repo = null!;
        private long _salesRepId;
        private string _reportsPath = null!;

        [SetUp]
        public async Task SeedData()
        {
            _repo = new Repository(UnitOfWork, Factory);

            _salesRepId = await _repo.Employees.Create(
                new Employee
                {
                    Name = "Jane Doe",
                    Role = EmployeeRole.SalesRep,
                    Email = "rep-analytics@test.com",
                    PasswordHash = string.Empty,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var companyId = await _repo.Companies.Create(
                new Company
                {
                    Name = "Analytics Co",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var contactId = await _repo.Contacts.Create(
                new Contact
                {
                    Name = "Report Contact",
                    Email = "report@test.com",
                    Phone = "555-111",
                    CompanyId = companyId,
                    CreatedBy = _salesRepId,
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    LastContactedOn = DateTime.UtcNow.AddHours(-1),
                },
                CancellationToken.None
            );

            var leadId = await _repo.Leads.Create(
                new Lead
                {
                    ContactId = contactId,
                    SalesRepId = _salesRepId,
                    Status = LeadStatus.Won,
                    CreatedAt = DateTime.UtcNow.AddHours(-10),
                },
                CancellationToken.None
            );

            await _repo.FollowUps.Create(
                new FollowUp
                {
                    LeadId = leadId,
                    AssignedTo = _salesRepId,
                    DueAt = DateTime.UtcNow.AddHours(-6),
                    CompletedAt = DateTime.UtcNow.AddHours(-5),
                    Notes = "Completed call",
                    CreatedAt = DateTime.UtcNow.AddHours(-7),
                },
                CancellationToken.None
            );

            await _repo.Orders.Create(
                new Order
                {
                    LeadId = leadId,
                    SalesRepId = _salesRepId,
                    TotalAmount = 125m,
                    CreatedAt = DateTime.UtcNow.AddHours(-4),
                },
                CancellationToken.None
            );

            _reportsPath = Path.Combine(
                Path.GetTempPath(),
                "salesplatform-activity-reports",
                Guid.NewGuid().ToString("N")
            );
            Directory.CreateDirectory(_reportsPath);
            Environment.SetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH", _reportsPath);
        }

        [TearDown]
        public void CleanupReports()
        {
            Environment.SetEnvironmentVariable("SALESPLATFORM_REPORTS_PATH", null);

            if (Directory.Exists(_reportsPath))
            {
                Directory.Delete(_reportsPath, recursive: true);
            }
        }

        [Test]
        public async Task GenerateActivityReport_UpdatesStatus_AndWritesCsv()
        {
            var reportId = Guid.NewGuid().ToString("D");
            const string timeZoneId = "Europe/Skopje";
            var reportTimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            var startDate = DateTime.UtcNow.AddDays(-2);
            var endDate = DateTime.UtcNow;
            var expectedStartDate = TimeZoneHelpers.FormatDate(startDate, reportTimeZone);
            var expectedEndDate = TimeZoneHelpers.FormatDate(endDate, reportTimeZone);
            var expectedStartDateKey = TimeZoneHelpers.FormatDateKey(startDate, reportTimeZone);
            var expectedEndDateKey = TimeZoneHelpers.FormatDateKey(endDate, reportTimeZone);

            await _repo.Analytics.CreateActivityReportEntry(
                reportId,
                _salesRepId,
                _salesRepId,
                startDate,
                endDate,
                CancellationToken.None
            );

            var generator = new GenerateActivityReportHandler(
                NullLogger<GenerateActivityReportHandler>.Instance,
                _repo,
                new ActivityReportOptions
                {
                    ReportsPath = _reportsPath,
                    MaxRangeDays = 31,
                    MaxActiveRequestsPerUser = 3,
                    RetentionDays = 7,
                }
            );

            await generator.Handle(
                new GenerateActivityReportQuery(
                    reportId,
                    _salesRepId,
                    startDate,
                    endDate,
                    timeZoneId
                ),
                CancellationToken.None
            );

            var statusHandler = new GetActivityReportByIdHandler(
                NullLogger<GetActivityReportByIdHandler>.Instance,
                new CurrentUserMock(_salesRepId, EmployeeRole.SalesRep),
                _repo
            );

            var report = await statusHandler.Handle(
                new GetActivityReportByIdQuery(reportId),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(report.Status, Is.EqualTo(ActivityReportStatus.Completed));
                Assert.That(report.FilePath, Is.Not.Null);
                Assert.That(
                    report.FileName,
                    Is.EqualTo(
                        $"activity-report-jane-doe-{_salesRepId}-{expectedStartDateKey}-{expectedEndDateKey}.csv"
                    )
                );
                Assert.That(
                    Path.GetFileName(report.FilePath!),
                    Is.EqualTo(
                        $"activity-report-jane-doe-{_salesRepId}-{expectedStartDateKey}-{expectedEndDateKey}-{reportId}.csv"
                    )
                );
                Assert.That(File.Exists(report.FilePath!), Is.True);
            });

            var csv = await File.ReadAllTextAsync(report.FilePath!);

            Assert.Multiple(() =>
            {
                Assert.That(
                    csv,
                    Does.Contain("ReportEmployee,ReportEmployeeId,StartDate,EndDate,ReportTimeZone")
                );
                Assert.That(
                    csv,
                    Does.Contain(
                        $"\"Jane Doe\",\"{_salesRepId}\",\"{expectedStartDate}\",\"{expectedEndDate}\",\"{timeZoneId}\""
                    )
                );
                Assert.That(
                    csv,
                    Does.Contain("ActivityDateTimeLocal,ActivityType,LeadName,LeadEmail")
                );
                Assert.That(csv, Does.Contain("Pitch"));
                Assert.That(csv, Does.Contain("Close"));
                Assert.That(csv, Does.Contain("FollowUp"));
            });
        }
    }
}
