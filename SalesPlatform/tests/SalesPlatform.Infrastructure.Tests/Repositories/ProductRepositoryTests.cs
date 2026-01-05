using SalesPlatform.Domain.Entities;
using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Data.Repositories;

namespace SalesPlatform.Infrastructure.Tests.Repositories
{
    [TestFixture]
    [NonParallelizable]
    public class ProductsRepositoryTests
    {
        protected DbConnectionFactory Factory = null!;
        protected ProductRepository Repo = null!;

        [SetUp]
        public void SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            Repo = new ProductRepository(Factory);
        }

        [TearDown]
        public async Task TearDown()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE operations_Products;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var cmd = await Factory.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }

        [Test]
        public async Task CreateAndGetById_Works()
        {
            var product = new Product
            {
                Name = "Laptop",
                Description = "Gaming Laptop",
                Price = 1999.99m,
                CreatedAt = DateTime.UtcNow
            };

            var id = await Repo.Create(product);
            var fetched = await Repo.GetById(id);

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
            await Repo.Create(new Product { Name = "P1", Description = null, Price = 10, CreatedAt = DateTime.UtcNow });
            await Repo.Create(new Product { Name = "P2", Description = "Desc", Price = 20, CreatedAt = DateTime.UtcNow });

            var list = await Repo.GetAll();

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
            var id = await Repo.Create(new Product { Name = "Old", Description = "OldDesc", Price = 50, CreatedAt = DateTime.UtcNow });

            var product = await Repo.GetById(id);
            if (product == null)
            {
                Assert.Fail();
                return;
            }

            product.Name = "New";
            product.Description = "NewDesc";
            product.Price = 75;
            await Repo.Update(product);

            var fetched = await Repo.GetById(id);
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
            var id = await Repo.Create(new Product { Name = "ToDelete", Description = null, Price = 10, CreatedAt = DateTime.UtcNow });

            await Repo.Delete(id);

            var fetched = await Repo.GetById(id);
            Assert.That(fetched, Is.Null);
        }
    }
}
