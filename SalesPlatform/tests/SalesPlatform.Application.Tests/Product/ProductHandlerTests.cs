using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Product.Commands;
using SalesPlatform.Application.Product.Handlers;
using SalesPlatform.Application.Product.Queries;
using SalesPlatform.Domain.Repositories;
using EmployeeRole = SalesPlatform.Domain.Enums.EmployeeRole;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Tests.Product
{
    [TestFixture]
    public class ProductHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;
        private Mock<IProductRepository> _repo = null!;
        private CreateProductHandler _createHandler = null!;
        private UpdateProductHandler _updateHandler = null!;
        private DeleteProductHandler _deleteHandler = null!;
        private GetProductByIdHandler _getByIdHandler = null!;
        private GetAllProductsHandler _getAllHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _repo = new Mock<IProductRepository>();
            _repo.Setup(x => x.Create(It.IsAny<Entities.Product>())).ReturnsAsync(999L);

            _currentUser = new Mock<ICurrentUser>();
            _currentUser.Setup(x => x.Role).Returns(EmployeeRole.Admin);

            _createHandler = new CreateProductHandler(
                new Mock<ILogger<CreateProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateHandler = new UpdateProductHandler(
                new Mock<ILogger<UpdateProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deleteHandler = new DeleteProductHandler(
                new Mock<ILogger<DeleteProductHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByIdHandler = new GetProductByIdHandler(_repo.Object);
            _getAllHandler = new GetAllProductsHandler(_repo.Object);
        }

        [Test]
        public async Task CreateProduct_ReturnsId()
        {
            var command = new CreateProductCommand(
                Name: "Laptop",
                Description: "High-end device",
                Price: 2500m
            );

            var id = await _createHandler.Handle(command);

            _repo.Verify(
                x =>
                    x.Create(
                        It.Is<Entities.Product>(p =>
                            p.Name == "Laptop"
                            && p.Description == "High-end device"
                            && p.Price == 2500m
                            && p.CreatedAt != default
                        )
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

            _repo.Setup(x => x.Update(It.IsAny<Entities.Product>())).ReturnsAsync(1);

            await _updateHandler.Handle(command);

            _repo.Verify(
                x =>
                    x.Update(
                        It.Is<Entities.Product>(p =>
                            p.Id == 1
                            && p.Name == "Updated"
                            && p.Description == null
                            && p.Price == 1999m
                        )
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task DeleteProduct_CallsRepository()
        {
            _repo.Setup(x => x.Delete(5)).ReturnsAsync(1);

            await _deleteHandler.Handle(new DeleteProductCommand(5));

            _repo.Verify(x => x.Delete(5), Times.Once);
        }

        [Test]
        public async Task GetProductById_ReturnsProduct()
        {
            var product = new Entities.Product { Id = 1, Name = "Phone" };
            _repo.Setup(x => x.GetById(1)).ReturnsAsync(product);

            var result = await _getByIdHandler.Handle(new GetProductByIdQuery(1));

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Name, Is.EqualTo("Phone"));
            });
        }

        [Test]
        public async Task GetAllProducts_ReturnsAll()
        {
            _repo
                .Setup(x => x.GetAll())
                .ReturnsAsync([
                    new Entities.Product { Id = 1, Name = "A" },
                    new Entities.Product { Id = 2, Name = "B" },
                ]);

            var result = await _getAllHandler.Handle(new GetAllProductsQuery());

            Assert.That(result, Has.Count.EqualTo(2));
        }
    }
}
