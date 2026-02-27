using Moq;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.DTOs;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Application.Tests.Analytics
{
    [TestFixture]
    public class AnalyticsHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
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

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
            _analyticsRepo = new Mock<IAnalyticsRepository>();
            _employeeRepo = new Mock<IEmployeeRepository>();
            
            _analyticsRepo.Setup(x => x.GetHighestGrossingProducts(1, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<HighestGrossingProductDto>
                {
                    new(1, "ProductA", 1000m)
                });

            _analyticsRepo.Setup(x => x.GetRevenueBySalesRep(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(new List<RevenueBySalesRepDto>
                {
                    new(2, 5000m)
                });

            _analyticsRepo.Setup(x => x.GetRevenueBySalesManager(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(new List<RevenueBySalesManagerDto>
                {
                    new(10, 15000m)
                });

            _analyticsRepo.Setup(x => x.GetRevenueByCompany(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<RevenueByCompanyDto>
                {
                    new(1, "Contoso", 10000m)
                });

            _analyticsRepo.Setup(x => x.GetRevenueByIndustry(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<RevenueByIndustryDto>
                {
                    new((CompanyIndustry)1, 20000m)
                });

            _analyticsRepo.Setup(x => x.GetDailyLoggedLeads(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(new List<DailyLoggedLeadsDto>
                {
                    new(DateTime.Today, 5)
                });

            _analyticsRepo.Setup(x => x.GetMonthlyLoggedLeads(It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
                .ReturnsAsync(new List<MonthlyLoggedLeadsDto>
                {
                    new(DateTime.Today.Year, DateTime.Today.Month, 50)
                });

            _analyticsRepo.Setup(x => x.GetAverageFollowUpsUntilDecision())
                .ReturnsAsync(2.5m);
            
            _employeeRepo.Setup(x => x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>()))
                .ReturnsAsync(true);

            _highestGrossingHandler = new GetHighestGrossingProductsHandler(_currentUser.Object, _analyticsRepo.Object);
            _revenueByRepHandler = new GetRevenueBySalesRepHandler(_currentUser.Object, _analyticsRepo.Object, _employeeRepo.Object);
            _revenueByManagerHandler = new GetRevenueBySalesManagerHandler(_currentUser.Object, _analyticsRepo.Object);
            _revenueByCompanyHandler = new GetRevenueByCompanyHandler(_currentUser.Object, _analyticsRepo.Object);
            _revenueByIndustryHandler = new GetRevenueByIndustryHandler(_currentUser.Object, _analyticsRepo.Object);
            _dailyLoggedHandler = new GetDailyLoggedLeadsHandler(_currentUser.Object, _analyticsRepo.Object, _employeeRepo.Object);
            _monthlyLoggedHandler = new GetMonthlyLoggedLeadsHandler(_currentUser.Object, _analyticsRepo.Object, _employeeRepo.Object);
            _avgFollowUpsHandler = new GetAverageFollowUpsUntilDecisionHandler(_currentUser.Object, _analyticsRepo.Object);
        }

        [Test]
        public async Task HighestGrossingProducts_ReturnsList()
        {
            var result = await _highestGrossingHandler.Handle(
                new GetHighestGrossingProductsQuery(1, DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].ProductName, Is.EqualTo("ProductA"));
        }

        [Test]
        public async Task RevenueBySalesRep_ReturnsList()
        {
            var result = await _revenueByRepHandler.Handle(
                new GetRevenueBySalesRepQuery(DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(5000m));
        }

        [Test]
        public async Task RevenueBySalesManager_ReturnsList()
        {
            var result = await _revenueByManagerHandler.Handle(
                new GetRevenueBySalesManagerQuery(DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(15000m));
        }

        [Test]
        public async Task RevenueByCompany_ReturnsList()
        {
            var result = await _revenueByCompanyHandler.Handle(
                new GetRevenueByCompanyQuery(DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].CompanyName, Is.EqualTo("Contoso"));
        }

        [Test]
        public async Task RevenueByIndustry_ReturnsList()
        {
            var result = await _revenueByIndustryHandler.Handle(
                new GetRevenueByIndustryQuery(DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Revenue, Is.EqualTo(20000m));
        }

        [Test]
        public async Task DailyLoggedLeads_ReturnsList()
        {
            var result = await _dailyLoggedHandler.Handle(
                new GetDailyLoggedLeadsQuery(DateTime.Today.AddDays(-7), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Count, Is.EqualTo(5));
        }

        [Test]
        public async Task MonthlyLoggedLeads_ReturnsList()
        {
            var result = await _monthlyLoggedHandler.Handle(
                new GetMonthlyLoggedLeadsQuery(DateTime.Today.AddMonths(-1), DateTime.Today)
            );
            
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Count, Is.EqualTo(50));
        }

        [Test]
        public async Task AverageFollowUpsUntilDecision_ReturnsValue()
        {
            var result = await _avgFollowUpsHandler.Handle(new GetAverageFollowUpsUntilDecisionQuery());
            Assert.That(result, Is.EqualTo(2.5m));
        }
    }
}