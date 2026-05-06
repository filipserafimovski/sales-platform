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

            var id = await _repository.Products.Create(product, CancellationToken.None);
            var fetched = await _repository.Products.GetById(id, CancellationToken.None);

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
            await _repository.Products.Create(
                new Product
                {
                    Name = "P1",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Products.Create(
                new Product
                {
                    Name = "P2",
                    Description = "Desc",
                    Price = 20,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var list = await _repository.Products.GetAll(1, 50, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(list.Items, Has.Count.EqualTo(2));
                Assert.That(list.TotalCount, Is.EqualTo(2));
                Assert.That(list.Items.Any(p => p.Name == "P1"));
                Assert.That(list.Items.Any(p => p.Name == "P2"));
            });
        }

        [Test]
        public async Task Update_Works()
        {
            var id = await _repository.Products.Create(
                new Product
                {
                    Name = "Old",
                    Description = "OldDesc",
                    Price = 50,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var product = await _repository.Products.GetById(id, CancellationToken.None);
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
            await _repository.Products.Update(updatedProduct, CancellationToken.None);

            var fetched = await _repository.Products.GetById(id, CancellationToken.None);
            Assert.Multiple(() =>
            {
                Assert.That(fetched!.Name, Is.EqualTo("New"));
                Assert.That(fetched.Description, Is.EqualTo("NewDesc"));
                Assert.That(fetched.Price, Is.EqualTo(75));
            });
        }

        [Test]
        public async Task SoftDelete_Works()
        {
            var id = await _repository.Products.Create(
                new Product
                {
                    Name = "ToDelete",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            await _repository.Products.SoftDelete(id, CancellationToken.None);

            var fetched = await _repository.Products.GetById(id, CancellationToken.None);
            Assert.That(fetched, Is.Null);
        }
    }
}
