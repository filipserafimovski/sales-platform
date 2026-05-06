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

        private Repository _repository = null!;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repository = new Repository(_unitOfWork, _factory);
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
            await _repository.Companies.Create(
                new Company()
                {
                    Name = "Company A",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.Create(
                new Company()
                {
                    Name = "Company B",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var companies = await _repository.Companies.GetAll(1, 50, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(companies.Items, Has.Count.EqualTo(2));
                Assert.That(companies.TotalCount, Is.EqualTo(2));
                Assert.That(companies.Items[0].Name, Is.EqualTo("Company A"));
                Assert.That(companies.Items[1].Name, Is.EqualTo("Company B"));
            });
        }

        [Test]
        public async Task GetById_ReturnsCorrectCompany()
        {
            var id = await _repository.Companies.Create(
                new Company()
                {
                    Name = "UniqueCo",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var company = await _repository.Companies.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(company, Is.Not.Null);
                Assert.That(company!.Name, Is.EqualTo("UniqueCo"));
            });
        }

        [Test]
        public async Task GetById_WithCustomIndustry_ReturnsCustomIndustry()
        {
            var id = await _repository.Companies.Create(
                new Company()
                {
                    Name = "CustomCo",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Biotechnology",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var company = await _repository.Companies.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(company, Is.Not.Null);
                Assert.That(company!.Industry, Is.EqualTo(CompanyIndustry.Other));
                Assert.That(company.CustomIndustryName, Is.EqualTo("Biotechnology"));
            });
        }

        [Test]
        public async Task Update_ReturnsUpdatedCompany()
        {
            var id = await _repository.Companies.Create(
                new Company()
                {
                    Name = "Company X",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var company = await _repository.Companies.GetById(id, CancellationToken.None);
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
            await _repository.Companies.Update(updatedCompany, CancellationToken.None);

            company = await _repository.Companies.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(company!.Name, Is.EqualTo("Company Y"));
                Assert.That(company.Industry, Is.EqualTo(CompanyIndustry.Retail));
            });
        }

        [Test]
        public async Task SoftDelete_DeletesSpecifiedCompany()
        {
            var id1 = await _repository.Companies.Create(
                new Company()
                {
                    Name = "Company X",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.Create(
                new Company()
                {
                    Name = "Company Y",
                    Industry = CompanyIndustry.Healthcare,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Companies.SoftDelete(id1, CancellationToken.None);

            var companies = await _repository.Companies.GetAll(1, 50, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(companies.Items, Has.Count.EqualTo(1));
                Assert.That(companies.TotalCount, Is.EqualTo(1));
                Assert.That(companies.Items[0].Name, Is.EqualTo("Company Y"));
            });
        }

        [Test]
        public async Task GetAll_WithDeletedOnly_ReturnsSoftDeletedCompaniesOnly()
        {
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Active Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Deleted Company",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.SoftDelete(deletedId, CancellationToken.None);

            var deletedCompanies = await _repository.Companies.GetAll(
                1,
                50,
                "Deleted",
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedCompanies.Items, Has.Count.EqualTo(1));
                Assert.That(deletedCompanies.TotalCount, Is.EqualTo(1));
                Assert.That(deletedCompanies.Items[0].Id, Is.EqualTo(deletedId));
            });
        }

        [Test]
        public async Task Restore_RestoresSoftDeletedCompany()
        {
            var id = await _repository.Companies.Create(
                new Company
                {
                    Name = "Restore Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.SoftDelete(id, CancellationToken.None);

            var affectedRows = await _repository.Companies.Restore(id, CancellationToken.None);
            var restored = await _repository.Companies.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored!.Name, Is.EqualTo("Restore Company"));
            });
        }

        [Test]
        public async Task HardDelete_RemovesSoftDeletedCompanyOnly()
        {
            var activeId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Active Hard Delete Company",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Deleted Hard Delete Company",
                    Industry = CompanyIndustry.Finance,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.SoftDelete(deletedId, CancellationToken.None);

            var activeRows = await _repository.Companies.HardDelete(
                activeId,
                CancellationToken.None
            );
            var deletedRows = await _repository.Companies.HardDelete(
                deletedId,
                CancellationToken.None
            );
            var activeCompany = await _repository.Companies.GetById(
                activeId,
                CancellationToken.None
            );
            var deletedCompany = await _repository.Companies.GetById(
                deletedId,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(deletedRows, Is.EqualTo(1));
                Assert.That(activeCompany, Is.Not.Null);
                Assert.That(deletedCompany, Is.Null);
            });
        }

        [Test]
        public async Task GetByNameAndIndustry_DeletedCompany_ReturnsNull()
        {
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Facebook",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var result = await _repository.Companies.GetByNameAndIndustry(
                "Facebook",
                CompanyIndustry.Tech,
                null,
                CancellationToken.None
            );

            await _repository.Companies.SoftDelete(result!.Id, CancellationToken.None);

            var resultAfterDeletion = await _repository.Companies.GetByNameAndIndustry(
                "Facebook",
                CompanyIndustry.Tech,
                null,
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(resultAfterDeletion, Is.Null);
            });
        }

        [Test]
        public async Task ExistsSoftDeletedByNameAndIndustry_ReturnsTrueOnlyForSoftDeletedCompany()
        {
            var activeId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Active Soft Check",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedId = await _repository.Companies.Create(
                new Company
                {
                    Name = "Deleted Soft Check",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Utilities",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.SoftDelete(deletedId, CancellationToken.None);

            var activeExistsAsDeleted =
                await _repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                    "Active Soft Check",
                    CompanyIndustry.Tech,
                    null,
                    CancellationToken.None
                );
            var deletedExistsAsDeleted =
                await _repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                    "Deleted Soft Check",
                    CompanyIndustry.Other,
                    "Utilities",
                    CancellationToken.None
                );
            var missingExistsAsDeleted =
                await _repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                    "Missing Soft Check",
                    CompanyIndustry.Tech,
                    null,
                    CancellationToken.None
                );

            Assert.Multiple(() =>
            {
                Assert.That(activeId, Is.GreaterThan(0));
                Assert.That(activeExistsAsDeleted, Is.False);
                Assert.That(deletedExistsAsDeleted, Is.True);
                Assert.That(missingExistsAsDeleted, Is.False);
            });
        }

        [Test]
        public async Task GetByNameAndIndustry_WithCustomIndustry_DistinguishesOtherCompanies()
        {
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Acme",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Biotechnology",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Acme",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Utilities",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var biotech = await _repository.Companies.GetByNameAndIndustry(
                "Acme",
                CompanyIndustry.Other,
                "Biotechnology",
                CancellationToken.None
            );
            var utilities = await _repository.Companies.GetByNameAndIndustry(
                "Acme",
                CompanyIndustry.Other,
                "Utilities",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(biotech, Is.Not.Null);
                Assert.That(biotech!.CustomIndustryName, Is.EqualTo("Biotechnology"));
                Assert.That(utilities, Is.Not.Null);
                Assert.That(utilities!.CustomIndustryName, Is.EqualTo("Utilities"));
                Assert.That(utilities.Id, Is.Not.EqualTo(biotech.Id));
            });
        }

        [Test]
        public async Task GetAll_ReturnsRequestedPageOnly()
        {
            for (var i = 0; i < 3; i++)
            {
                await _repository.Companies.Create(
                    new Company
                    {
                        Name = $"Company {i}",
                        Industry = CompanyIndustry.Tech,
                        CreatedAt = DateTime.UtcNow.AddMinutes(i),
                    },
                    CancellationToken.None
                );
            }

            var page = await _repository.Companies.GetAll(2, 1, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(page.Items, Has.Count.EqualTo(1));
                Assert.That(page.TotalCount, Is.EqualTo(3));
                Assert.That(page.Page, Is.EqualTo(2));
                Assert.That(page.PageSize, Is.EqualTo(1));
                Assert.That(page.TotalPages, Is.EqualTo(3));
            });
        }

        [Test]
        public async Task GetAll_WithSearch_FiltersBeforePagination()
        {
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Atlas Electricity",
                    Industry = CompanyIndustry.Other,
                    CustomIndustryName = "Utilities",
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Companies.Create(
                new Company
                {
                    Name = "Acme Tech",
                    Industry = CompanyIndustry.Tech,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var byName = await _repository.Companies.GetAll(1, 50, "atlas", CancellationToken.None);
            var byCustomIndustry = await _repository.Companies.GetAll(
                1,
                50,
                "utilities",
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(byName.Items, Has.Count.EqualTo(1));
                Assert.That(byName.Items[0].Name, Is.EqualTo("Atlas Electricity"));
                Assert.That(byCustomIndustry.Items, Has.Count.EqualTo(1));
                Assert.That(byCustomIndustry.Items[0].CustomIndustryName, Is.EqualTo("Utilities"));
            });
        }
    }
}
