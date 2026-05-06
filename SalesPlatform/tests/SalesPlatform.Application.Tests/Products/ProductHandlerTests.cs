using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Products.Handlers;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Products
{
    [TestFixture]
    public class ProductHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<ICache> _cache = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<IProductRepository> _productRepo = null!;

        private CreateProductHandler _createHandler = null!;
        private UpdateProductHandler _updateHandler = null!;
        private SoftDeleteProductHandler _deleteHandler = null!;
        private GetProductByIdHandler _getByIdHandler = null!;
        private GetAllProductsHandler _getAllHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _repo = new Mock<IRepository>();

            _cache = new Mock<ICache>();

            _productRepo = new Mock<IProductRepository>();
            _productRepo
                .Setup(x => x.Create(It.IsAny<Product>(), CancellationToken.None))
                .ReturnsAsync(999L);

            _employeeRepo = new Mock<IEmployeeRepository>();

            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.SetupGet(x => x.Products).Returns(_productRepo.Object);

            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _createHandler = new CreateProductHandler(
                new Mock<ILogger<CreateProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _updateHandler = new UpdateProductHandler(
                new Mock<ILogger<UpdateProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _deleteHandler = new SoftDeleteProductHandler(
                new Mock<ILogger<SoftDeleteProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object,
                _cache.Object
            );
            _getByIdHandler = new GetProductByIdHandler(_repo.Object);
            _getAllHandler = new GetAllProductsHandler(_repo.Object, _cache.Object);
        }

        [Test]
        public async Task CreateProduct_ReturnsId()
        {
            var command = new CreateProductCommand(
                Name: "Laptop",
                Description: "High-end device",
                Price: 2500m
            );

            var id = await _createHandler.Handle(command, CancellationToken.None);

            _productRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Product>(p =>
                            p.Name == "Laptop"
                            && p.Description == "High-end device"
                            && p.Price == 2500m
                            && p.CreatedAt != default
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(id, Is.EqualTo(999L));
        }

        [Test]
        public async Task UpdateProduct_CallsRepository()
        {
            var command = new UpdateProductCommand(
                Id: 1,
                Name: "Updated",
                Description: null,
                Price: 1999m
            );

            _productRepo
                .Setup(x => x.Update(It.IsAny<Product>(), CancellationToken.None))
                .ReturnsAsync(1);

            await _updateHandler.Handle(command, CancellationToken.None);

            _productRepo.Verify(
                x =>
                    x.Update(
                        It.Is<Product>(p =>
                            p.Id == 1
                            && p.Name == "Updated"
                            && p.Description == null
                            && p.Price == 1999m
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task SoftDeleteProduct_CallsRepository()
        {
            _productRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 5,
                        Name = "To delete",
                        Price = 10m,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedToProduct(5, CancellationToken.None))
                .ReturnsAsync(0);
            _productRepo.Setup(x => x.SoftDelete(5, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteProductCommand(5), CancellationToken.None);

            _productRepo.Verify(x => x.SoftDelete(5, CancellationToken.None), Times.Once);
        }

        [Test]
        public void SoftDeleteProduct_ThrowsIfAssignedToActiveEmployees()
        {
            _productRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync(
                    new Product
                    {
                        Id = 5,
                        Name = "Assigned",
                        Price = 10m,
                    }
                );
            _employeeRepo
                .Setup(x => x.CountAssignedToProduct(5, CancellationToken.None))
                .ReturnsAsync(2);

            var ex = Assert.ThrowsAsync<BusinessRuleException>(() =>
                _deleteHandler.Handle(new SoftDeleteProductCommand(5), CancellationToken.None)
            );

            Assert.That(
                ex!.Message,
                Is.EqualTo("Product cannot be deleted while assigned to 2 active employee(s).")
            );
            _productRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void SoftDeleteProduct_ThrowsIfNotFound()
        {
            _productRepo
                .Setup(x => x.GetById(5, CancellationToken.None))
                .ReturnsAsync((Product?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(new SoftDeleteProductCommand(5), CancellationToken.None)
            );
            _employeeRepo.Verify(
                x => x.CountAssignedToProduct(It.IsAny<long>(), CancellationToken.None),
                Times.Never
            );
            _productRepo.Verify(
                x => x.SoftDelete(It.IsAny<long>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public async Task GetProductById_ReturnsProduct()
        {
            var product = new Product
            {
                Id = 1,
                Name = "Phone",
                Description = "Value for money",
                Price = 50m,
            };
            _productRepo.Setup(x => x.GetById(1, CancellationToken.None)).ReturnsAsync(product);

            var result = await _getByIdHandler.Handle(
                new GetProductByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Phone"));
            });
        }

        [Test]
        public async Task GetAllProducts_ReturnsAll()
        {
            _productRepo
                .Setup(x => x.GetAll(1, 50, CancellationToken.None))
                .ReturnsAsync(
                    new PagedResult<Product>(
                        [
                            new Product
                            {
                                Id = 1,
                                Name = "A",
                                Description = "Desc1",
                                Price = 20m,
                            },
                            new Product
                            {
                                Id = 2,
                                Name = "B",
                                Description = "Desc2",
                                Price = 30m,
                            },
                        ],
                        1,
                        50,
                        2
                    )
                );

            var result = await _getAllHandler.Handle(
                new GetAllProductsQuery(1, 50),
                CancellationToken.None
            );

            Assert.That(result.Items, Has.Count.EqualTo(2));
        }
    }
}
