using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class ProductRepositoryTests
    {
        private DbConnectionFactory _factory = null!;
        private UnitOfWork _unitOfWork = null!;

        private ProductRepository _repo = null!;

        [SetUp]
        public async Task SetUp()
        {
            _factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            _unitOfWork = await UnitOfWork.CreateAsync(_factory);

            _repo = new ProductRepository(_unitOfWork);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE operations_Products;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await _factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);

            await cmd.ExecuteNonQueryAsync();

            await _unitOfWork.DisposeAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var product = new Product
            {
                Name = "Laptop",
                Description = "Gaming Laptop",
                Price = 1999.99m,
                CreatedAt = DateTime.UtcNow,
            };

            var id = await _repo.Create(product, CancellationToken.None);
            var fetched = await _repo.GetById(id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(fetched, Is.Not.Null);
                Assert.That(fetched!.Name, Is.EqualTo(product.Name));
                Assert.That(fetched.Description, Is.EqualTo(product.Description));
                Assert.That(fetched.Price, Is.EqualTo(product.Price));
            });
        }

        [Test]
        public async Task GetAll_ReturnsAllProducts()
        {
            await _repo.Create(
                new Product
                {
                    Name = "P1",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repo.Create(
                new Product
                {
                    Name = "P2",
                    Description = "Desc",
                    Price = 20,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var list = await _repo.GetAll(CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(list, Has.Count.EqualTo(2));
                Assert.That(list.Any(p => p.Name == "P1"));
                Assert.That(list.Any(p => p.Name == "P2"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await _repo.Create(
                new Product
                {
                    Name = "Old",
                    Description = "OldDesc",
                    Price = 50,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var product = await _repo.GetById(id, CancellationToken.None);
            if (product == null)
            {
                Assert.Fail();
                return;
            }

            var updatedProduct = new Product()
            {
                Id = product.Id,
                Name = "New",
                Description = "NewDesc",
                Price = 75,
            };
            await _repo.Update(updatedProduct, CancellationToken.None);

            var fetched = await _repo.GetById(id, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(fetched!.Name, Is.EqualTo("New"));
                Assert.That(fetched.Description, Is.EqualTo("NewDesc"));
                Assert.That(fetched.Price, Is.EqualTo(75));
            });
        }

        [Test]
        public async Task Delete_Works()
        {
            var id = await _repo.Create(
                new Product
                {
                    Name = "ToDelete",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repo.Delete(id, CancellationToken.None);

            var fetched = await _repo.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);
        }
    }
}
