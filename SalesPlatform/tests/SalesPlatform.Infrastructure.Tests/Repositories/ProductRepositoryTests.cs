using SalesPlatform.Application.Common.Sorting;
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

        [Test]
        public async Task GetAll_WithDeletedOnly_ReturnsSoftDeletedProductsOnly()
        {
            await _repository.Products.Create(
                new Product
                {
                    Name = "Active Product",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedProductId = await _repository.Products.Create(
                new Product
                {
                    Name = "Deleted Product",
                    Description = null,
                    Price = 20,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Products.SoftDelete(deletedProductId, CancellationToken.None);

            var deletedProducts = await _repository.Products.GetAll(
                1,
                50,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedProducts.Items, Has.Count.EqualTo(1));
                Assert.That(deletedProducts.TotalCount, Is.EqualTo(1));
                Assert.That(deletedProducts.Items[0].Id, Is.EqualTo(deletedProductId));
            });
        }

        [Test]
        public async Task GetAll_WithDeletedOnlyAndSearch_FiltersSoftDeletedProducts()
        {
            var matchingProductId = await _repository.Products.Create(
                new Product
                {
                    Name = "Archived Analytics Suite",
                    Description = "Enterprise analytics",
                    Price = 20,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var otherProductId = await _repository.Products.Create(
                new Product
                {
                    Name = "Archived Dialer",
                    Description = "Outbound calling",
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Products.SoftDelete(matchingProductId, CancellationToken.None);
            await _repository.Products.SoftDelete(otherProductId, CancellationToken.None);

            var deletedProducts = await _repository.Products.GetAll(
                1,
                50,
                CancellationToken.None,
                deletedOnly: true,
                search: "analytics"
            );

            Assert.Multiple(() =>
            {
                Assert.That(deletedProducts.Items, Has.Count.EqualTo(1));
                Assert.That(deletedProducts.TotalCount, Is.EqualTo(1));
                Assert.That(deletedProducts.Items[0].Id, Is.EqualTo(matchingProductId));
            });
        }

        [Test]
        public async Task GetAll_WithSearchAndSort_FiltersAndOrdersProducts()
        {
            await _repository.Products.Create(
                new Product
                {
                    Name = "Analytics Basic",
                    Description = "Reporting suite",
                    Price = 30,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                },
                CancellationToken.None
            );
            await _repository.Products.Create(
                new Product
                {
                    Name = "Analytics Pro",
                    Description = "Reporting suite",
                    Price = 10,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-1),
                },
                CancellationToken.None
            );
            await _repository.Products.Create(
                new Product
                {
                    Name = "Dialer",
                    Description = "Outbound calls",
                    Price = 1,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );

            var products = await _repository.Products.GetAll(
                1,
                50,
                CancellationToken.None,
                search: "Analytics",
                sortBy: "Price",
                sortDirection: SortDirection.Asc
            );

            Assert.Multiple(() =>
            {
                Assert.That(
                    products.Items.Select(p => p.Name).ToArray(),
                    Is.EqualTo(new[] { "Analytics Pro", "Analytics Basic" })
                );
                Assert.That(products.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Restore_RestoresSoftDeletedProduct()
        {
            var productId = await _repository.Products.Create(
                new Product
                {
                    Name = "Restore Product",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Products.SoftDelete(productId, CancellationToken.None);

            var affectedRows = await _repository.Products.Restore(
                productId,
                CancellationToken.None
            );
            var restored = await _repository.Products.GetById(productId, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(affectedRows, Is.EqualTo(1));
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored!.Name, Is.EqualTo("Restore Product"));
            });
        }

        [Test]
        public async Task HardDelete_RemovesSoftDeletedProductOnly()
        {
            var activeProductId = await _repository.Products.Create(
                new Product
                {
                    Name = "Active Hard Delete",
                    Description = null,
                    Price = 10,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            var deletedProductId = await _repository.Products.Create(
                new Product
                {
                    Name = "Deleted Hard Delete",
                    Description = null,
                    Price = 20,
                    CreatedAt = DateTime.UtcNow,
                },
                CancellationToken.None
            );
            await _repository.Products.SoftDelete(deletedProductId, CancellationToken.None);

            var activeRows = await _repository.Products.HardDelete(
                activeProductId,
                CancellationToken.None
            );
            var deletedRows = await _repository.Products.HardDelete(
                deletedProductId,
                CancellationToken.None
            );
            var activeProduct = await _repository.Products.GetById(
                activeProductId,
                CancellationToken.None
            );
            var deletedProduct = await _repository.Products.GetById(
                deletedProductId,
                CancellationToken.None,
                deletedOnly: true
            );

            Assert.Multiple(() =>
            {
                Assert.That(activeRows, Is.EqualTo(0));
                Assert.That(deletedRows, Is.EqualTo(1));
                Assert.That(activeProduct, Is.Not.Null);
                Assert.That(deletedProduct, Is.Null);
            });
        }
    }
}
