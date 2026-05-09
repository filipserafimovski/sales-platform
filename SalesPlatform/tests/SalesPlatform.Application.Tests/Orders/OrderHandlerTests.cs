using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Orders.Commands;
using SalesPlatform.Application.Orders.DTOs;
using SalesPlatform.Application.Orders.Handlers;
using SalesPlatform.Application.Orders.Queries;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Orders
{
    [TestFixture]
    public class OrderHandlersTests
    {
        private Mock<ICurrentUser> _currentUser = null!;

        private Mock<IRepository> _repo = null!;
        private Mock<IOrderRepository> _orderRepo = null!;
        private Mock<IEmployeeRepository> _employeeRepo = null!;
        private Mock<ICompanyRepository> _companyRepo = null!;
        private Mock<ILeadRepository> _leadRepo = null!;
        private Mock<IOrderItemRepository> _orderItemRepo = null!;
        private Mock<IAnalyticsRepository> _analyticsRepo = null!;
        private Mock<ICache> _cache = null!;
        private Mock<IUnitOfWork> _unitOfWork = null!;

        private CreateOrderHandler _createHandler = null!;
        private SoftDeleteOrderHandler _deleteHandler = null!;
        private RestoreOrderHandler _restoreHandler = null!;
        private HardDeleteOrderHandler _hardDeleteHandler = null!;
        private GetOrderByIdHandler _getByIdHandler = null!;
        private GetOrdersByCompanyIdHandler _getByCompanyIdHandler = null!;
        private GetAllOrdersHandler _getAllHandler = null!;
        private GetSoftDeletedOrdersHandler _getSoftDeletedHandler = null!;
        private UpdateOrderLockHandler _updateLockHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _currentUser = new Mock<ICurrentUser>();
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

            _repo = new Mock<IRepository>();

            _orderRepo = new Mock<IOrderRepository>();
            _orderRepo
                .Setup(x => x.Create(It.IsAny<Order>(), CancellationToken.None))
                .ReturnsAsync(101L);

            _employeeRepo = new Mock<IEmployeeRepository>();
            _employeeRepo
                .Setup(x =>
                    x.IsManagedBy(It.IsAny<long>(), It.IsAny<long>(), CancellationToken.None)
                )
                .ReturnsAsync(true);

            _companyRepo = new Mock<ICompanyRepository>();

            _leadRepo = new Mock<ILeadRepository>();
            _orderItemRepo = new Mock<IOrderItemRepository>();
            _analyticsRepo = new Mock<IAnalyticsRepository>();
            _cache = new Mock<ICache>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _unitOfWork
                .Setup(x => x.BeginTransactionAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork
                .Setup(x => x.CommitAsync(CancellationToken.None))
                .Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.RollbackAsync()).Returns(Task.CompletedTask);

            _repo.SetupGet(x => x.Orders).Returns(_orderRepo.Object);
            _repo.SetupGet(x => x.Employees).Returns(_employeeRepo.Object);
            _repo.SetupGet(x => x.Companies).Returns(_companyRepo.Object);
            _repo.SetupGet(x => x.Leads).Returns(_leadRepo.Object);
            _repo.SetupGet(x => x.OrderItems).Returns(_orderItemRepo.Object);
            _repo.SetupGet(x => x.Analytics).Returns(_analyticsRepo.Object);

            _createHandler = new CreateOrderHandler(
                new Mock<ILogger<CreateOrderHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _deleteHandler = new SoftDeleteOrderHandler(
                new Mock<ILogger<SoftDeleteOrderHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _restoreHandler = new RestoreOrderHandler(
                new Mock<ILogger<RestoreOrderHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _repo.Object
            );
            _hardDeleteHandler = new HardDeleteOrderHandler(
                new Mock<ILogger<HardDeleteOrderHandler>>().Object,
                _currentUser.Object,
                _cache.Object,
                _unitOfWork.Object,
                _repo.Object
            );
            _getByIdHandler = new GetOrderByIdHandler(
                new Mock<ILogger<GetOrderByIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getByCompanyIdHandler = new GetOrdersByCompanyIdHandler(
                new Mock<ILogger<GetOrdersByCompanyIdHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getAllHandler = new GetAllOrdersHandler(
                new Mock<ILogger<GetAllOrdersHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _getSoftDeletedHandler = new GetSoftDeletedOrdersHandler(
                new Mock<ILogger<GetSoftDeletedOrdersHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
            _updateLockHandler = new UpdateOrderLockHandler(
                new Mock<ILogger<UpdateOrderLockHandler>>().Object,
                _currentUser.Object,
                _repo.Object
            );
        }

        [Test]
        public async Task CreateOrder_ReturnsId()
        {
            _leadRepo
                .Setup(x => x.GetById(10, CancellationToken.None, false))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 10,
                        SalesRepId = 2,
                        Status = LeadStatus.Won,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _employeeRepo
                .Setup(x => x.GetById(2, CancellationToken.None))
                .ReturnsAsync(
                    new Employee
                    {
                        Id = 2,
                        Role = EmployeeRole.SalesRep,
                        ManagerId = 5,
                    }
                );

            _currentUser.SetupGet(x => x.EmployeeId).Returns(2);

            var command = new CreateOrderCommand(LeadId: 10);

            var result = await _createHandler.Handle(command, CancellationToken.None);

            _orderRepo.Verify(
                x =>
                    x.Create(
                        It.Is<Order>(o =>
                            o.LeadId == 10
                            && o.SalesRepId == 2
                            && o.OverseenByManagerId == 5
                            && o.TotalAmount == 0
                            && o.CreatedAt != default
                        ),
                        CancellationToken.None
                    ),
                Times.Once
            );

            Assert.That(result, Is.EqualTo(101L));
        }

        [Test]
        public async Task SoftDeleteOrder_DeletesExistingOrder()
        {
            _orderRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _deleteHandler.Handle(new SoftDeleteOrderCommand(1), CancellationToken.None);

            _orderRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
        }

        [Test]
        public void SoftDeleteOrder_ThrowsIfNotFound()
        {
            _orderRepo.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(0);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _deleteHandler.Handle(new SoftDeleteOrderCommand(1), CancellationToken.None)
            );
            _orderRepo.Verify(x => x.SoftDelete(1, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task GetSoftDeletedOrders_PassesSearchToRepository()
        {
            _orderRepo
                .Setup(x => x.GetAll(1, 10, "Alice", CancellationToken.None, true))
                .ReturnsAsync(new PagedResult<OrderDto>([], 1, 10, 0));

            await _getSoftDeletedHandler.Handle(
                new GetSoftDeletedOrdersQuery(1, 10, "Alice"),
                CancellationToken.None
            );

            _orderRepo.Verify(
                x => x.GetAll(1, 10, "Alice", CancellationToken.None, true),
                Times.Once
            );
        }

        [Test]
        public async Task RestoreOrder_RestoresSoftDeletedOrder()
        {
            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Order
                    {
                        Id = 1,
                        LeadId = 2,
                        SalesRepId = 3,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync(
                    new Lead
                    {
                        Id = 2,
                        SalesRepId = 3,
                        Status = LeadStatus.Won,
                        CreatedAt = DateTime.UtcNow,
                    }
                );
            _orderRepo.Setup(x => x.Restore(1, CancellationToken.None)).ReturnsAsync(1);

            await _restoreHandler.Handle(new RestoreOrderCommand(1), CancellationToken.None);

            _orderRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Once);
            _cache.Verify(
                x =>
                    x.RemoveByPrefixAsync(
                        CacheKeys.Analytics.RevenueBySalesRepPrefix(3),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _analyticsRepo.Verify(
                x =>
                    x.RebuildQuarterlyLeaderboard(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public void RestoreOrder_ThrowsIfLeadIsSoftDeleted()
        {
            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Order
                    {
                        Id = 1,
                        LeadId = 2,
                        SalesRepId = 3,
                    }
                );
            _leadRepo
                .Setup(x => x.GetById(2, CancellationToken.None, false))
                .ReturnsAsync((Lead?)null);

            Assert.ThrowsAsync<BusinessRuleException>(() =>
                _restoreHandler.Handle(new RestoreOrderCommand(1), CancellationToken.None)
            );

            _orderRepo.Verify(x => x.Restore(1, CancellationToken.None), Times.Never);
        }

        [Test]
        public async Task HardDeleteOrder_HardDeletesOrderItemsThenOrderInTransaction()
        {
            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync(
                    new Order
                    {
                        Id = 1,
                        LeadId = 2,
                        SalesRepId = 3,
                        OverseenByManagerId = 4,
                        TotalAmount = 100m,
                    }
                );
            _orderRepo.Setup(x => x.HardDelete(1, CancellationToken.None)).ReturnsAsync(1);

            await _hardDeleteHandler.Handle(new HardDeleteOrderCommand(1), CancellationToken.None);

            _unitOfWork.Verify(x => x.BeginTransactionAsync(CancellationToken.None), Times.Once);
            _orderRepo.Verify(x => x.GetById(1, CancellationToken.None, true), Times.Once);
            _orderItemRepo.Verify(
                x => x.HardDeleteByOrderId(1, CancellationToken.None),
                Times.Once
            );
            _orderRepo.Verify(x => x.HardDelete(1, CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Never);
            _analyticsRepo.Verify(
                x =>
                    x.RebuildQuarterlyLeaderboard(
                        It.IsAny<DateTime>(),
                        It.IsAny<DateTime>(),
                        CancellationToken.None
                    ),
                Times.Once
            );
            _cache.Verify(
                x =>
                    x.RemoveByPrefixAsync(
                        CacheKeys.Analytics.RevenueBySalesRepPrefix(3),
                        CancellationToken.None
                    ),
                Times.Once
            );
        }

        [Test]
        public void HardDeleteOrder_ThrowsIfSoftDeletedOrderNotFound_AndRollsBack()
        {
            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None, true))
                .ReturnsAsync((Order?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _hardDeleteHandler.Handle(new HardDeleteOrderCommand(1), CancellationToken.None)
            );

            _orderItemRepo.Verify(
                x => x.HardDeleteByOrderId(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _orderRepo.Verify(
                x => x.HardDelete(It.IsAny<long>(), It.IsAny<CancellationToken>()),
                Times.Never
            );
            _unitOfWork.Verify(x => x.RollbackAsync(), Times.Once);
        }

        [Test]
        public async Task GetOrderById_ReturnsOrder()
        {
            _orderRepo
                .Setup(x => x.GetById(1, CancellationToken.None, false))
                .ReturnsAsync(
                    new Order
                    {
                        Id = 1,
                        SalesRepId = 2,
                        TotalAmount = 1000m,
                    }
                );

            _orderRepo
                .Setup(x => x.GetDtoById(1, CancellationToken.None))
                .ReturnsAsync(new OrderDto() { Id = 1 });

            var result = await _getByIdHandler.Handle(
                new GetOrderByIdQuery(1),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Id, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task GetOrdersByCompanyId_ReturnsList()
        {
            var list = new List<OrderDto>
            {
                new() { Id = 1, TotalAmount = 1000m },
                new() { Id = 2, TotalAmount = 1500m },
            };

            _orderRepo
                .Setup(x => x.GetByCompanyId(1, 1, 50, CancellationToken.None))
                .ReturnsAsync(new PagedResult<OrderDto>(list, 1, 50, list.Count));
            _companyRepo
                .Setup(x => x.GetById(1, CancellationToken.None, false))
                .ReturnsAsync(
                    new Company()
                    {
                        Id = 1,
                        Name = "Co1",
                        Industry = CompanyIndustry.Retail,
                        CreatedAt = DateTime.Now,
                    }
                );

            var result = await _getByCompanyIdHandler.Handle(
                new GetOrdersByCompanyIdQuery(1, 1, 50),
                CancellationToken.None
            );

            Assert.Multiple(() =>
            {
                Assert.That(result.Items, Has.Count.EqualTo(2));
                Assert.That(result.TotalCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task GetAllOrders_ReturnsList()
        {
            var list = new List<OrderDto>
            {
                new() { Id = 1, TotalAmount = 1000m },
                new() { Id = 2, TotalAmount = 2000m },
            };

            _orderRepo
                .Setup(x => x.GetAll(1, 50, null, CancellationToken.None, false))
                .ReturnsAsync(new PagedResult<OrderDto>(list, 1, 50, list.Count));

            var result = await _getAllHandler.Handle(
                new GetAllOrdersQuery(1, 50),
                CancellationToken.None
            );

            Assert.That(result.Items, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task GetAllOrders_PassesSearchAndSortToRepository()
        {
            _orderRepo
                .Setup(x =>
                    x.GetAll(
                        1,
                        25,
                        "Alice",
                        CancellationToken.None,
                        false,
                        "TotalAmount",
                        SortDirection.Asc
                    )
                )
                .ReturnsAsync(new PagedResult<OrderDto>([], 1, 25, 0));

            await _getAllHandler.Handle(
                new GetAllOrdersQuery(
                    1,
                    25,
                    Search: "Alice",
                    SortBy: "TotalAmount",
                    SortDirection: SortDirection.Asc
                ),
                CancellationToken.None
            );

            _orderRepo.Verify(
                x =>
                    x.GetAll(
                        1,
                        25,
                        "Alice",
                        CancellationToken.None,
                        false,
                        "TotalAmount",
                        SortDirection.Asc
                    ),
                Times.Once
            );
        }

        [Test]
        public async Task GetAllOrders_AdminManagerScope_ReturnsManagedRepOrders()
        {
            var list = new List<OrderDto>
            {
                new() { Id = 7, TotalAmount = 500m },
            };

            _employeeRepo
                .Setup(x => x.GetManagedSalesRepIds(9, CancellationToken.None))
                .ReturnsAsync([3L, 4L]);
            _orderRepo
                .Setup(x =>
                    x.GetBySalesReps(
                        It.Is<IReadOnlyList<long>>(ids => ids.SequenceEqual(new[] { 3L, 4L })),
                        1,
                        25,
                        null,
                        CancellationToken.None
                    )
                )
                .ReturnsAsync(new PagedResult<OrderDto>(list, 1, 25, list.Count));

            var result = await _getAllHandler.Handle(
                new GetAllOrdersQuery(1, 25, ManagerId: 9),
                CancellationToken.None
            );

            Assert.That(result.Items, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task UpdateOrderLock_Updates_When_Admin()
        {
            _orderRepo
                .Setup(x => x.GetById(10, CancellationToken.None, false))
                .ReturnsAsync(new Order { Id = 10, SalesRepId = 2 });
            _orderRepo
                .Setup(x => x.UpdateLockState(10, true, CancellationToken.None))
                .ReturnsAsync(1);

            await _updateLockHandler.Handle(
                new UpdateOrderLockCommand(10, true),
                CancellationToken.None
            );

            _orderRepo.Verify(x => x.UpdateLockState(10, true, CancellationToken.None), Times.Once);
        }

        [Test]
        public async Task UpdateOrderLock_Updates_When_Owner()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesRep);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(2);
            _orderRepo
                .Setup(x => x.GetById(10, CancellationToken.None, false))
                .ReturnsAsync(new Order { Id = 10, SalesRepId = 2 });
            _orderRepo
                .Setup(x => x.UpdateLockState(10, false, CancellationToken.None))
                .ReturnsAsync(1);

            await _updateLockHandler.Handle(
                new UpdateOrderLockCommand(10, false),
                CancellationToken.None
            );

            _orderRepo.Verify(
                x => x.UpdateLockState(10, false, CancellationToken.None),
                Times.Once
            );
        }

        [Test]
        public void UpdateOrderLock_Denies_Manager()
        {
            _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);
            _currentUser.SetupGet(x => x.EmployeeId).Returns(4);
            _orderRepo
                .Setup(x => x.GetById(10, CancellationToken.None, false))
                .ReturnsAsync(new Order { Id = 10, SalesRepId = 2 });

            Assert.ThrowsAsync<ForbiddenException>(() =>
                _updateLockHandler.Handle(
                    new UpdateOrderLockCommand(10, true),
                    CancellationToken.None
                )
            );

            _orderRepo.Verify(
                x => x.UpdateLockState(It.IsAny<long>(), It.IsAny<bool>(), CancellationToken.None),
                Times.Never
            );
        }

        [Test]
        public void UpdateOrderLock_Throws_When_OrderMissing()
        {
            _orderRepo
                .Setup(x => x.GetById(10, CancellationToken.None, false))
                .ReturnsAsync((Order?)null);

            Assert.ThrowsAsync<NotFoundException>(() =>
                _updateLockHandler.Handle(
                    new UpdateOrderLockCommand(10, true),
                    CancellationToken.None
                )
            );
        }
    }
}
