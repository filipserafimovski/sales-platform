using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.BackgroundJobs;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics;
using SalesPlatform.Application.Analytics.Commands;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Jobs;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Commission.SalesManager;
using SalesPlatform.Domain.Commission.SalesRep;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Analytics
{
    [TestFixture]
    public class AnalyticsHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<ICache> _cache = null!;
        private Mock<IBackgroundJobScheduler> _scheduler = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;

        private GetHighestGrossingProductsHandler _highestGrossingHandler = null!;
        private GetRevenueBySalesRepHandler _revenueByRepHandler = null!;
        private GetRevenueBySalesManagerHandler _revenueByManagerHandler = null!;
        private GetRevenueByCompanyHandler _revenueByCompanyHandler = null!;
        private GetRevenueByIndustryHandler _revenueByIndustryHandler = null!;
        private GetDailyLoggedLeadsHandler _dailyLoggedHandler = null!;
        private GetMonthlyLoggedLeadsHandler _monthlyLoggedHandler = null!;
        private GetAverageFollowUpsUntilDecisionHandler _avgFollowUpsHandler = null!;
        private GetQuarterlyLeaderboardHandler _quarterlyLeaderboardHandler = null!;
        private RequestActivityReportHandler _requestActivityReportHandler = null!;
        private GetActivityReportByIdHandler _getActivityReportByIdHandler = null!;
        private GetMyActivityReportsHandler _getMyActivityReportsHandler = null!;
        private ActivityReportOptions _activityReportOptions = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _cache = new Mock<ICache>();
            _scheduler = new Mock<IBackgroundJobScheduler>();
            _activityReportOptions = new ActivityReportOptions
            {
                ReportsPath = Path.Combine(Path.GetTempPath(), "salesplatform-test-reports"),
                MaxRangeDays = 31,
                MaxActiveRequestsPerUser = 3,
                RetentionDays = 7,
            };

            _analyticsRepo = new Mock<IAnalyticsRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();

            _analyticsRepo
                .Setup(x =>
                    x.GetHighestGrossingProducts(
                        1,
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new List<HighestGrossingProduct> { new(1, "ProductA", 1000m) });

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueBySalesRep(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None,
                        null
                    )
                )
                .ReturnsAsync(new List<RevenueBySalesRep> { new(2, 5000m) });

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueBySalesManager(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None,
                        null
                    )
                )
                .ReturnsAsync(new List<RevenueBySalesManager> { new(10, 15000m) });

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueByCompany(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new List<RevenueByCompany> { new(1, "Contoso", 10000m) });

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueByIndustry(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new List<RevenueByIndustry> { new("Finance", 20000m) });

            _analyticsRepo
                .Setup(x =>
                    x.GetDailyLoggedLeads(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None,
                        null
                    )
                )
                .ReturnsAsync(new List<DailyLoggedLeads> { new(DateTime.Today, 5) });

            _analyticsRepo
                .Setup(x =>
                    x.GetMonthlyLoggedLeads(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None,
                        null
                    )
                )
                .ReturnsAsync(
                    new List<MonthlyLoggedLeads>
                    {
                        new(DateTime.Today.Year, DateTime.Today.Month, 50),
                    }
                );

            _analyticsRepo
                .Setup(x => x.GetAverageFollowUpsUntilDecision(CancellationToken.None))
                .ReturnsAsync(2.5m);
            _analyticsRepo
                .Setup(x => x.CountActiveActivityReports(It.IsAny<long>(), CancellationToken.None))
                .ReturnsAsync(0);

            _analyticsRepo
                .Setup(x =>
                    x.GetQuarterlyLeaderboard(
                        It.IsAny<DateTime>(),
                        It.IsAny<int>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(
                    new List<QuarterlyLeaderboardEntry>
                    {
                        new(2, "Rep", EmployeeRole.SalesRep, 10, "Manager", 5000m, 1),
                    }
                );

            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(true);

            _repo = new Mock<IRepository>();

            _repo.SetupGet(x => x.Analytics).Returns(_analyticsRepo.Object);
            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);

            _highestGrossingHandler = new GetHighestGrossingProductsHandler(
                new Mock<ILogger<GetHighestGrossingProductsHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _revenueByRepHandler = new GetRevenueBySalesRepHandler(
                new Mock<ILogger<GetRevenueBySalesRepHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _revenueByManagerHandler = new GetRevenueBySalesManagerHandler(
                new Mock<ILogger<GetRevenueBySalesManagerHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _revenueByCompanyHandler = new GetRevenueByCompanyHandler(
                new Mock<ILogger<GetRevenueByCompanyHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _revenueByIndustryHandler = new GetRevenueByIndustryHandler(
                new Mock<ILogger<GetRevenueByIndustryHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _dailyLoggedHandler = new GetDailyLoggedLeadsHandler(
                new Mock<ILogger<GetDailyLoggedLeadsHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _monthlyLoggedHandler = new GetMonthlyLoggedLeadsHandler(
                new Mock<ILogger<GetMonthlyLoggedLeadsHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _avgFollowUpsHandler = new GetAverageFollowUpsUntilDecisionHandler(
                new Mock<ILogger<GetAverageFollowUpsUntilDecisionHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _quarterlyLeaderboardHandler = new GetQuarterlyLeaderboardHandler(
                new Mock<ILogger<GetQuarterlyLeaderboardHandler>>().Object,
                _repo.Object
            );
            _requestActivityReportHandler = new RequestActivityReportHandler(
                new Mock<ILogger<RequestActivityReportHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _scheduler.Object,
                _activityReportOptions
            );
            _getActivityReportByIdHandler = new GetActivityReportByIdHandler(
                new Mock<ILogger<GetActivityReportByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getMyActivityReportsHandler = new GetMyActivityReportsHandler(
                new Mock<ILogger<GetMyActivityReportsHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task HighestGrossingProducts_ReturnsList()
        {
            var result = await _highestGrossingHandler.Handle(
                new GetHighestGrossingProductsQuery(
                    1,
                    DateTime.Today.AddMonths(-1),
                    DateTime.Today
                ),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].ProductName, Is.EqualTo("ProductA"));
        }

        [Test]
        public async Task RevenueBySalesRep_ReturnsList()
        {
            var result = await _revenueByRepHandler.Handle(
                new GetRevenueBySalesRepQuery(DateTime.Today.AddMonths(-1), DateTime.Today),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(5000m));
        }

        [Test]
        public async Task RevenueBySalesManager_ReturnsList()
        {
            var result = await _revenueByManagerHandler.Handle(
                new GetRevenueBySalesManagerQuery(DateTime.Today.AddMonths(-1), DateTime.Today),
                CancellationToken.None
            );
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(15000m));
        }

        [Test]
        public async Task RevenueByCompany_ReturnsList()
        {
            _cache
                .Setup(x =>
                    x.GetAsync<IReadOnlyList<RevenueByCompany>>(
                        It.IsAny<string>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((IReadOnlyList<RevenueByCompany>?)null);

            var result = await _revenueByCompanyHandler.Handle(
                new GetRevenueByCompanyQuery(DateTime.Today.AddMonths(-1), DateTime.Today),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].CompanyName, Is.EqualTo("Contoso"));
            _cache.Verify(
                x =>
                    x.GetAsync<IReadOnlyList<RevenueByCompany>>(
                        CacheKeys.Analytics.RevenueByCompany(
                            DateTime.Today.AddMonths(-1),
                            DateTime.Today
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task RevenueByIndustry_ReturnsList()
        {
            _cache
                .Setup(x =>
                    x.GetAsync<IReadOnlyList<RevenueByIndustry>>(
                        It.IsAny<string>(),
                        CancellationToken.None
                    )
                )
                .ReturnsAsync((IReadOnlyList<RevenueByIndustry>?)null);

            var result = await _revenueByIndustryHandler.Handle(
                new GetRevenueByIndustryQuery(DateTime.Today.AddMonths(-1), DateTime.Today),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(20000m));
            _cache.Verify(
                x =>
                    x.GetAsync<IReadOnlyList<RevenueByIndustry>>(
                        CacheKeys.Analytics.RevenueByIndustry(
                            DateTime.Today.AddMonths(-1),
                            DateTime.Today
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task DailyLoggedLeads_ReturnsList()
        {
            var result = await _dailyLoggedHandler.Handle(
                new GetDailyLoggedLeadsQuery(DateTime.Today.AddDays(-7), DateTime.Today),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Count, Is.EqualTo(5));
        }

        [Test]
        public async Task MonthlyLoggedLeads_ReturnsList()
        {
            var result = await _monthlyLoggedHandler.Handle(
                new GetMonthlyLoggedLeadsQuery(DateTime.Today.AddMonths(-1), DateTime.Today),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Count, Is.EqualTo(50));
        }

        [Test]
        public async Task AverageFollowUpsUntilDecision_ReturnsValue()
        {
            var result = await _avgFollowUpsHandler.Handle(
                new GetAverageFollowUpsUntilDecisionQuery(),
                CancellationToken.None
            );
            Assert.That(result, Is.EqualTo(2.5m));
        }

        [Test]
        public async Task QuarterlyLeaderboard_ReturnsList_ForAnyAuthenticatedUser()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);

            var result = await _quarterlyLeaderboardHandler.Handle(
                new GetQuarterlyLeaderboardQuery(DateTime.UtcNow),
                CancellationToken.None
            );

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(result[0].EmployeeName, Is.EqualTo("Rep"));
                Assert.That(result[0].Revenue, Is.EqualTo(5000m));
                Assert.That(result[0].Rank, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task RequestActivityReport_CreatesEntry_AndQueuesJob()
        {
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

            var result = await _requestActivityReportHandler.Handle(
                new RequestActivityReportCommand(
                    2,
                    DateTime.UtcNow.AddDays(-7),
                    DateTime.UtcNow,
                    "Europe/Skopje"
                ),
                CancellationToken.None
            );

            Assert.That(Guid.TryParse(result, out _), Is.True);
            _analyticsRepo.Verify(
                x =>
                    x.CreateActivityReportEntry(
                        result,
                        2,
                        10,
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _scheduler.Verify(
                x => x.Enqueue(It.IsAny<Expression<Func<GenerateActivityReportJob, Task>>>()),
                Times.Once
            );
        }

        [Test]
        public void RequestActivityReport_Throws_WhenRangeExceedsLimit()
        {
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

            var startDate = DateTime.UtcNow.AddDays(-40);
            var endDate = DateTime.UtcNow;

            var ex = Assert.ThrowsAsync<ValidationException>(() =>
                _requestActivityReportHandler.Handle(
                    new RequestActivityReportCommand(2, startDate, endDate, "Europe/Skopje"),
                    CancellationToken.None
                )
            );

            Assert.That(ex!.Message, Does.Contain("31 days"));
        }

        [Test]
        public void RequestActivityReport_Throws_WhenRequesterHasTooManyActiveReports()
        {
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _analyticsRepo
                .Setup(x => x.CountActiveActivityReports(10, CancellationToken.None))
                .ReturnsAsync(3);

            var ex = Assert.ThrowsAsync<BusinessRuleException>(() =>
                _requestActivityReportHandler.Handle(
                    new RequestActivityReportCommand(
                        2,
                        DateTime.UtcNow.AddDays(-7),
                        DateTime.UtcNow,
                        "Europe/Skopje"
                    ),
                    CancellationToken.None
                )
            );

            Assert.That(ex!.Message, Does.Contain("active activity report"));
        }

        [Test]
        public async Task GetActivityReportById_ReturnsReport_WhenAuthorized()
        {
            var report = new ActivityReportRecord(
                "report-1",
                2,
                null,
                10,
                DateTime.UtcNow.AddDays(-7),
                DateTime.UtcNow,
                ActivityReportStatus.Completed,
                "/tmp/report.csv",
                "report.csv",
                null,
                DateTime.UtcNow.AddMinutes(-5),
                DateTime.UtcNow
            );

            _analyticsRepo
                .Setup(x => x.GetActivityReportById("report-1", CancellationToken.None))
                .ReturnsAsync(report);

            var result = await _getActivityReportByIdHandler.Handle(
                new GetActivityReportByIdQuery("report-1"),
                CancellationToken.None
            );

            Assert.That(result, Is.EqualTo(report));
        }

        [Test]
        public async Task GetMyActivityReports_ReturnsReportsRequestedByCurrentUser()
        {
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);

            var reports = new List<ActivityReportRecord>
            {
                new(
                    "report-1",
                    2,
                    null,
                    10,
                    DateTime.UtcNow.AddDays(-7),
                    DateTime.UtcNow.AddDays(-1),
                    ActivityReportStatus.Completed,
                    "/tmp/report-1.csv",
                    "report-1.csv",
                    null,
                    DateTime.UtcNow.AddMinutes(-10),
                    DateTime.UtcNow.AddMinutes(-5)
                ),
            };

            _analyticsRepo
                .Setup(x => x.GetActivityReportsRequestedBy(10, 1, 50, CancellationToken.None))
                .ReturnsAsync(new PagedResult<ActivityReportRecord>(reports, 1, 50, reports.Count));

            var result = await _getMyActivityReportsHandler.Handle(
                new GetMyActivityReportsQuery(1, 50),
                CancellationToken.None
            );

            Assert.That(result.Items, Is.EqualTo(reports));
        }

        [Test]
        public void GetActivityReportById_Throws_WhenManagerAccessesOtherTeam()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            _employeeRepo
                .Setup(x => x.IsManagedBy(20, 10, CancellationToken.None))
                .ReturnsAsync(false);

            _analyticsRepo
                .Setup(x => x.GetActivityReportById("report-2", CancellationToken.None))
                .ReturnsAsync(
                    new ActivityReportRecord(
                        "report-2",
                        20,
                        null,
                        20,
                        DateTime.UtcNow.AddDays(-7),
                        DateTime.UtcNow,
                        ActivityReportStatus.Queued,
                        null,
                        null,
                        null,
                        DateTime.UtcNow,
                        null
                    )
                );

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _getActivityReportByIdHandler.Handle(
                    new GetActivityReportByIdQuery("report-2"),
                    CancellationToken.None
                )
            );
        }

        [Test]
        public async Task CommissionPreview_ReturnsCorrectValues_ForSalesRep()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(2);
            var expectedStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            var expectedEnd = expectedStart.AddMonths(1);

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueBySalesRep(expectedStart, expectedEnd, CancellationToken.None, 2)
                )
                .ReturnsAsync(new List<RevenueBySalesRep> { new(2, 5000m) });

            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 2 });

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            var (
                totalRevenue,
                commission,
                commissionRatePercent,
                currentThreshold,
                nextThreshold,
                nextCommissionRatePercent
            ) = await handler.Handle(new GetCommissionPreviewQuery(2), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(totalRevenue, Is.EqualTo(5000m));
                Assert.That(
                    commission,
                    Is.EqualTo(SalesRepCommissionStrategyFactory.Get(5000m).Calculate(5000m))
                );
                Assert.That(commissionRatePercent, Is.EqualTo(5m));
                Assert.That(currentThreshold, Is.EqualTo(0m));
                Assert.That(nextThreshold, Is.EqualTo(10_000m));
                Assert.That(nextCommissionRatePercent, Is.EqualTo(7.5m));
            });
        }

        [Test]
        public async Task CommissionPreview_ReturnsCorrectValues_ForSalesManager()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            var expectedStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            var expectedEnd = expectedStart.AddMonths(1);

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueBySalesManager(
                        expectedStart,
                        expectedEnd,
                        CancellationToken.None,
                        10
                    )
                )
                .ReturnsAsync(new List<RevenueBySalesManager> { new(10, 15000m) });

            _employeeRepo
                .Setup(x => x.GetById(10, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 10, Role = EmployeeRole.SalesManager });

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            var (
                totalRevenue,
                commission,
                commissionRatePercent,
                currentThreshold,
                nextThreshold,
                nextCommissionRatePercent
            ) = await handler.Handle(new GetCommissionPreviewQuery(10), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(totalRevenue, Is.EqualTo(15000m));
                Assert.That(
                    commission,
                    Is.EqualTo(SalesManagerCommissionStrategyFactory.Get(15000m).Calculate(15000m))
                );
                Assert.That(commissionRatePercent, Is.EqualTo(3m));
                Assert.That(currentThreshold, Is.EqualTo(0m));
                Assert.That(nextThreshold, Is.EqualTo(50_000m));
                Assert.That(nextCommissionRatePercent, Is.EqualTo(5m));
            });
        }

        [Test]
        public void CommissionPreview_Throws_ForUnsupportedRole()
        {
            _employeeRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 5, Role = EmployeeRole.Admin });

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.Handle(new GetCommissionPreviewQuery(5), CancellationToken.None)
            );
        }

        [Test]
        public void CommissionPreview_Throws_WhenSalesRepAccessesOtherRep()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(2);

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            // Trying to get commission for EmployeeId 5 (not self)
            Assert.ThrowsAsync<ForbiddenException>(() =>
                handler.Handle(new GetCommissionPreviewQuery(5), CancellationToken.None)
            );
        }

        [Test]
        public void CommissionPreview_Throws_WhenSalesManagerAccessesNonTeamMember()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);

            // Simulate employee 20 is NOT managed by manager 10
            _employeeRepo
                .Setup(x => x.IsManagedBy(20, 10, CancellationToken.None))
                .ReturnsAsync(false);

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            Assert.ThrowsAsync<ForbiddenException>(() =>
                handler.Handle(new GetCommissionPreviewQuery(20), CancellationToken.None)
            );
        }

        [Test]
        public async Task CommissionPreview_Succeeds_WhenSalesManagerAccessesTeamMember()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
            var expectedStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            var expectedEnd = expectedStart.AddMonths(1);

            _employeeRepo
                .Setup(x => x.GetById(15, CancellationToken.None))
                .ReturnsAsync(new Employee() { Id = 15, Role = EmployeeRole.SalesRep });

            _analyticsRepo
                .Setup(x =>
                    x.GetRevenueBySalesRep(expectedStart, expectedEnd, CancellationToken.None, 15)
                )
                .ReturnsAsync(new List<RevenueBySalesRep> { new(15, 7000m) });

            var handler = new GetCommissionPreviewHandler(
                new Mock<ILogger<GetCommissionPreviewHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );

            var (
                totalRevenue,
                commission,
                commissionRatePercent,
                currentThreshold,
                nextThreshold,
                nextCommissionRatePercent
            ) = await handler.Handle(new GetCommissionPreviewQuery(15), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(totalRevenue, Is.EqualTo(7000m));
                Assert.That(
                    commission,
                    Is.EqualTo(SalesRepCommissionStrategyFactory.Get(7000m).Calculate(7000m))
                );
                Assert.That(commissionRatePercent, Is.EqualTo(5m));
                Assert.That(currentThreshold, Is.EqualTo(0m));
                Assert.That(nextThreshold, Is.EqualTo(10_000m));
                Assert.That(nextCommissionRatePercent, Is.EqualTo(7.5m));
            });
        }
    }
}
