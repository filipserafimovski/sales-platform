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
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private CompanyRepository _repo = null!;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repo = new CompanyRepository(_unitOfWork);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = "DELETE FROM operations_Companies;";

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);

            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task GetAll_ReturnsInsertedCompanies()
        {
            await _repo.Create(
                new Company()
                {
                    Name = "Company A",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Create(
                new Company()
                {
                    Name = "Company B",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var companies = await _repo.GetAll(CancellationToken.None);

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
            var id = await _repo.Create(
                new Company()
                {
                    Name = "UniqueCo",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var company = await _repo.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(company, Is.Not.Null);
                Assert.That(company!.Name, Is.EqualTo("UniqueCo"));
            });
        }

        [Test]
        public async Task Update_ReturnsUpdatedCompany()
        {
            var id = await _repo.Create(
                new Company()
                {
                    Name = "Company X",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var company = await _repo.GetById(id, CancellationToken.None);
            if (company is null)
            {
                return;
            }

            var updatedCompany = new Company()
            {
                Id = id,
                Name = "Company Y",
                Industry = CompanyIndustry.Retail,
            };
            await _repo.Update(updatedCompany, CancellationToken.None);

            company = await _repo.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(company!.Name, Is.EqualTo("Company Y"));
                Assert.That(company.Industry, Is.EqualTo(CompanyIndustry.Retail));
            });
        }

        [Test]
        public async Task Delete_DeletesSpecifiedCompany()
        {
            var id1 = await _repo.Create(
                new Company()
                {
                    Name = "Company X",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Create(
                new Company()
                {
                    Name = "Company Y",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repo.Delete(id1, CancellationToken.None);

            var companies = await _repo.GetAll(CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(companies, Has.Count.EqualTo(1));
                Assert.That(companies[0].Name, Is.EqualTo("Company Y"));
            });
        }

        [Test]
        public async Task GetByNameAndIndustry_DeletedCompany_ReturnsNull()
        {
            await _repo.Create(
                new Company
                {
                    Name = "Facebook",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var result = await _repo.GetByNameAndIndustry(
                "Facebook",
                CompanyIndustry.Tech,
                CancellationToken.None
            );

            await _repo.Delete(result!.Id, CancellationToken.None);

            var resultAfterDeletion = await _repo.GetByNameAndIndustry(
                "Facebook",
                CompanyIndustry.Tech,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(resultAfterDeletion, Is.Null);
            });
        }
    }
}
