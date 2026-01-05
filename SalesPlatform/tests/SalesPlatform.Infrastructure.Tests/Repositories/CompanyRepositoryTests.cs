using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class CompanyRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;

        [SetUp]
        public async Task SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = "DELETE FROM operations_Companies;";
            await using var cmd = await Factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        [Test]
        public async Task GetAll_ReturnsInsertedCompanies()
        {
            var repo = new CompanyRepository(Factory);

            await repo.Create(new Company() { Name = "Company A", Industry = CompanyIndustry.Tech, CreatedAt = DateTime.UtcNow});
            await repo.Create(new Company() { Name = "Company B", Industry = CompanyIndustry.Finance, CreatedAt = DateTime.UtcNow });

            var companies = await repo.GetAll();

            Assert.Multiple(() =>
            {
                Assert.That(companies, Has.Count.EqualTo(2));
                Assert.That(companies.Any(c => c.Name == "Company A"));
                Assert.That(companies.Any(c => c.Name == "Company B"));
            });
        }

        [Test]
        public async Task GetById_ReturnsCorrectCompany()
        {
            var repo = new CompanyRepository(Factory);

            var id = await repo.Create(new Company() { Name = "UniqueCo", Industry = CompanyIndustry.Healthcare, CreatedAt = DateTime.UtcNow });

            var company = await repo.GetById(id);

            Assert.Multiple(() =>
            {
                Assert.That(company, Is.Not.Null);
                Assert.That(company!.Name, Is.EqualTo("UniqueCo"));
            });
        }

        [Test]
        public async Task Update_ReturnsUpdatedCompany()
        {
            var repo = new CompanyRepository(Factory);

            var id = await repo.Create(new Company() { Name = "Company X", Industry = CompanyIndustry.Healthcare, CreatedAt = DateTime.UtcNow });

            var company = await repo.GetById(id);
            if (company is null)
            {
                return;
            }

            company.Name = "Company Y";
            company.Industry = CompanyIndustry.Retail;
            await repo.Update(company);

            company = await repo.GetById(id);

            Assert.Multiple(() =>
            {
                Assert.That(company!.Name, Is.EqualTo("Company Y"));
                Assert.That(company!.Industry, Is.EqualTo(CompanyIndustry.Retail));
            });
        }

        [Test]
        public async Task Delete_DeletesSpecifiedCompany()
        {
            var repo = new CompanyRepository(Factory);

            var id1 = await repo.Create(new Company() { Name = "Company X", Industry = CompanyIndustry.Healthcare, CreatedAt = DateTime.UtcNow });
            var id2 = await repo.Create(new Company() { Name = "Company Y", Industry = CompanyIndustry.Healthcare, CreatedAt = DateTime.UtcNow });

            await repo.Delete(id1);

            var companies = await repo.GetAll();

            Assert.Multiple(() =>
            {
                Assert.That(companies, Has.Count.EqualTo(1));
                Assert.That(companies[0].Name, Is.EqualTo("Company Y"));
            });
        }
    }
}
