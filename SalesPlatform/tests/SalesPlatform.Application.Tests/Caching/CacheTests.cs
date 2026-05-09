using Microsoft.Extensions.Logging;
using Moq;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.Caching;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Analytics.Handlers;
using SalesPlatform.Application.Analytics.Queries;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Common.Caching;
using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Common.Sorting;
using SalesPlatform.Application.Employees.Commands;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Handlers;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.NoCallList.Commands;
using SalesPlatform.Application.NoCallList.DTOs;
using SalesPlatform.Application.NoCallList.Handlers;
using SalesPlatform.Application.NoCallList.Queries;
using SalesPlatform.Application.Products.Commands;
using SalesPlatform.Application.Products.DTOs;
using SalesPlatform.Application.Products.Handlers;
using SalesPlatform.Application.Products.Queries;
using SalesPlatform.Domain.Analytics;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Tests.Caching;

[TestFixture]
public sealed class CacheTests
{
    private Mock<ICurrentUser> _currentUser = null!;
    private Mock<ICache> _cache = null!;
    private Mock<IRepository> _repository = null!;
    private Mock<IAnalyticsRepository> _analyticsRepository = null!;
    private Mock<IEmployeeRepository> _employeeRepository = null!;
    private Mock<INoCallListRepository> _noCallListRepository = null!;
    private Mock<IProductRepository> _productRepository = null!;

    [SetUp]
    public void SetUp()
    {
        _currentUser = new Mock<ICurrentUser>();
        _currentUser.SetupGet(x => x.EmployeeId).Returns(1);
        _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);

        _cache = new Mock<ICache>();
        _repository = new Mock<IRepository>();
        _analyticsRepository = new Mock<IAnalyticsRepository>();
        _employeeRepository = new Mock<IEmployeeRepository>();
        _noCallListRepository = new Mock<INoCallListRepository>();
        _productRepository = new Mock<IProductRepository>();

        _repository.SetupGet(x => x.Analytics).Returns(_analyticsRepository.Object);
        _repository.SetupGet(x => x.Employees).Returns(_employeeRepository.Object);
        _repository.SetupGet(x => x.NoCallList).Returns(_noCallListRepository.Object);
        _repository.SetupGet(x => x.Products).Returns(_productRepository.Object);
    }

    [Test]
    public async Task GetAllProducts_CacheHit_ReturnsCachedPageWithoutRepositoryCall()
    {
        var key = $"{CacheKeys.Products.GetAll()}:p:2:s:10:q::sort::Desc";
        var cached = new PagedResult<ProductDto>(
            [new ProductDto(5, "Cached", null, 11m, DateTime.UtcNow)],
            2,
            10,
            1
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<ProductDto>>(key, CancellationToken.None))
            .ReturnsAsync(cached);

        var handler = new GetAllProductsHandler(_repository.Object, _cache.Object);

        var result = await handler.Handle(new GetAllProductsQuery(2, 10), CancellationToken.None);

        Assert.That(result, Is.SameAs(cached));
        _productRepository.Verify(
            x =>
                x.GetAll(
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    CancellationToken.None,
                    It.IsAny<bool>(),
                    It.IsAny<string?>(),
                    It.IsAny<string?>(),
                    It.IsAny<SortDirection>()
                ),
            Times.Never
        );
        VerifyCacheSetNever<PagedResult<ProductDto>>();
    }

    [Test]
    public async Task GetAllProducts_CacheMiss_FetchesRepositoryAndStoresPage()
    {
        var key = $"{CacheKeys.Products.GetAll()}:p:2:s:10:q::sort::Desc";
        var repositoryPage = new PagedResult<Product>(
            [
                new Product
                {
                    Id = 7,
                    Name = "Repository",
                    Price = 12m,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
            2,
            10,
            11
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<ProductDto>>(key, CancellationToken.None))
            .ReturnsAsync((PagedResult<ProductDto>?)null);
        _productRepository
            .Setup(x =>
                x.GetAll(2, 10, CancellationToken.None, false, null, null, SortDirection.Desc)
            )
            .ReturnsAsync(repositoryPage);

        var handler = new GetAllProductsHandler(_repository.Object, _cache.Object);

        var result = await handler.Handle(new GetAllProductsQuery(2, 10), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Items.Single().Id, Is.EqualTo(7));
            Assert.That(result.Page, Is.EqualTo(2));
            Assert.That(result.PageSize, Is.EqualTo(10));
            Assert.That(result.TotalCount, Is.EqualTo(11));
        });
        _productRepository.Verify(
            x => x.GetAll(2, 10, CancellationToken.None, false, null, null, SortDirection.Desc),
            Times.Once
        );
        VerifyCacheSet(
            key,
            (PagedResult<ProductDto> page) => page.Items.Single().Id == 7,
            TimeSpan.FromDays(30)
        );
    }

    [Test]
    public async Task GetAllProducts_CacheMiss_UsesSortInKeyAndRepositoryCall()
    {
        var key = $"{CacheKeys.Products.GetAll()}:p:1:s:25:q:desk:sort:Name:Asc";
        var repositoryPage = new PagedResult<Product>(
            [
                new Product
                {
                    Id = 8,
                    Name = "Desk",
                    Price = 100m,
                    CreatedAt = DateTime.UtcNow,
                },
            ],
            1,
            25,
            1
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<ProductDto>>(key, CancellationToken.None))
            .ReturnsAsync((PagedResult<ProductDto>?)null);
        _productRepository
            .Setup(x =>
                x.GetAll(1, 25, CancellationToken.None, false, "desk", "Name", SortDirection.Asc)
            )
            .ReturnsAsync(repositoryPage);

        var handler = new GetAllProductsHandler(_repository.Object, _cache.Object);

        var result = await handler.Handle(
            new GetAllProductsQuery(1, 25, "desk", "Name", SortDirection.Asc),
            CancellationToken.None
        );

        Assert.That(result.Items.Single().Id, Is.EqualTo(8));
        _productRepository.Verify(
            x => x.GetAll(1, 25, CancellationToken.None, false, "desk", "Name", SortDirection.Asc),
            Times.Once
        );
        VerifyCacheSet(
            key,
            (PagedResult<ProductDto> page) => page.Items.Single().Id == 8,
            TimeSpan.FromDays(30)
        );
    }

    [Test]
    public async Task GetNoCallList_CacheMiss_UsesNormalizedSearchKeyAndStoresResult()
    {
        var key = $"{CacheKeys.NoCallList}:p:1:s:12:q:contoso:sort::Desc";
        var repositoryPage = new PagedResult<NoCallListEntryDto>(
            [new NoCallListEntryDto { Id = 4, ContactName = "Contoso Contact" }],
            1,
            12,
            1
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<NoCallListEntryDto>>(key, CancellationToken.None))
            .ReturnsAsync((PagedResult<NoCallListEntryDto>?)null);
        _noCallListRepository
            .Setup(x =>
                x.GetAll(1, 12, "  Contoso  ", CancellationToken.None, null, SortDirection.Desc)
            )
            .ReturnsAsync(repositoryPage);

        var handler = new GetNoCallListHandler(
            new Mock<ILogger<CheckContactNoCallHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        var result = await handler.Handle(
            new GetNoCallListQuery(1, 12, "  Contoso  "),
            CancellationToken.None
        );

        Assert.That(result.Items.Single().Id, Is.EqualTo(4));
        _noCallListRepository.Verify(
            x => x.GetAll(1, 12, "  Contoso  ", CancellationToken.None, null, SortDirection.Desc),
            Times.Once
        );
        VerifyCacheSet(
            key,
            (PagedResult<NoCallListEntryDto> page) => page.Items.Single().Id == 4,
            TimeSpan.FromHours(1)
        );
    }

    [Test]
    public async Task GetNoCallList_CacheMiss_UsesSortInKeyAndRepositoryCall()
    {
        var key = $"{CacheKeys.NoCallList}:p:1:s:12:q:contoso:sort:Entity:Asc";
        var repositoryPage = new PagedResult<NoCallListEntryDto>(
            [new NoCallListEntryDto { Id = 5, CompanyName = "Contoso" }],
            1,
            12,
            1
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<NoCallListEntryDto>>(key, CancellationToken.None))
            .ReturnsAsync((PagedResult<NoCallListEntryDto>?)null);
        _noCallListRepository
            .Setup(x =>
                x.GetAll(1, 12, "  Contoso  ", CancellationToken.None, "Entity", SortDirection.Asc)
            )
            .ReturnsAsync(repositoryPage);

        var handler = new GetNoCallListHandler(
            new Mock<ILogger<CheckContactNoCallHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        var result = await handler.Handle(
            new GetNoCallListQuery(1, 12, "  Contoso  ", "Entity", SortDirection.Asc),
            CancellationToken.None
        );

        Assert.That(result.Items.Single().Id, Is.EqualTo(5));
        _noCallListRepository.Verify(
            x =>
                x.GetAll(1, 12, "  Contoso  ", CancellationToken.None, "Entity", SortDirection.Asc),
            Times.Once
        );
        VerifyCacheSet(
            key,
            (PagedResult<NoCallListEntryDto> page) => page.Items.Single().Id == 5,
            TimeSpan.FromHours(1)
        );
    }

    [Test]
    public async Task GetAllEmployees_ManagerCacheMiss_UsesManagedTeamKeyAndStoresResult()
    {
        _currentUser.SetupGet(x => x.EmployeeId).Returns(10);
        _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.SalesManager);

        var key = $"{CacheKeys.Employees.GetAllManagedBy(10)}:p:1:s:25:q:rep:sort::Desc";
        var repositoryPage = new PagedResult<EmployeeDto>(
            [
                new EmployeeDto
                {
                    Id = 20,
                    Name = "Rep",
                    Role = EmployeeRole.SalesRep,
                },
            ],
            1,
            25,
            1
        );

        _cache
            .Setup(x => x.GetAsync<PagedResult<EmployeeDto>>(key, CancellationToken.None))
            .ReturnsAsync((PagedResult<EmployeeDto>?)null);
        _employeeRepository
            .Setup(x =>
                x.GetByManagerId(10, 1, 25, CancellationToken.None, "rep", null, SortDirection.Desc)
            )
            .ReturnsAsync(repositoryPage);

        var handler = new GetAllEmployeesHandler(
            new Mock<ILogger<GetAllEmployeesHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        var result = await handler.Handle(
            new GetAllEmployeesQuery(1, 25, "rep"),
            CancellationToken.None
        );

        Assert.That(result.Items.Single().Id, Is.EqualTo(20));
        _employeeRepository.Verify(
            x =>
                x.GetByManagerId(
                    10,
                    1,
                    25,
                    CancellationToken.None,
                    "rep",
                    null,
                    SortDirection.Desc
                ),
            Times.Once
        );
        _employeeRepository.Verify(
            x =>
                x.GetAll(
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    CancellationToken.None,
                    It.IsAny<string?>(),
                    It.IsAny<bool>(),
                    It.IsAny<string?>(),
                    It.IsAny<SortDirection>()
                ),
            Times.Never
        );
        VerifyCacheSet(
            key,
            (PagedResult<EmployeeDto> page) => page.Items.Single().Id == 20,
            TimeSpan.FromDays(30)
        );
    }

    [Test]
    public async Task RevenueBySalesRep_CacheHit_ReturnsCachedScopedRevenueWithoutRepositoryCall()
    {
        var startDate = new DateTime(2026, 1, 1);
        var endDate = new DateTime(2026, 2, 1);
        var key = CacheKeys.Analytics.RevenueBySalesRep(9, 3, startDate, endDate);
        IReadOnlyList<RevenueBySalesRep> cached = [new RevenueBySalesRep(9, 123m, "Rep")];

        _cache
            .Setup(x => x.GetAsync<IReadOnlyList<RevenueBySalesRep>>(key, CancellationToken.None))
            .ReturnsAsync(cached);

        var handler = new GetRevenueBySalesRepHandler(
            new Mock<ILogger<GetRevenueBySalesRepHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        var result = await handler.Handle(
            new GetRevenueBySalesRepQuery(startDate, endDate, 9, 3),
            CancellationToken.None
        );

        Assert.That(result, Is.SameAs(cached));
        _analyticsRepository.Verify(
            x =>
                x.GetRevenueBySalesRep(
                    It.IsAny<DateTime>(),
                    It.IsAny<DateTime>(),
                    CancellationToken.None,
                    It.IsAny<long?>(),
                    It.IsAny<long?>()
                ),
            Times.Never
        );
        VerifyCacheSetNever<IReadOnlyList<RevenueBySalesRep>>();
    }

    [Test]
    public async Task RevenueBySalesRep_CacheMiss_FetchesRepositoryAndStoresScopedRevenue()
    {
        var startDate = new DateTime(2026, 1, 1);
        var endDate = new DateTime(2026, 2, 1);
        var key = CacheKeys.Analytics.RevenueBySalesRep(9, 3, startDate, endDate);
        IReadOnlyList<RevenueBySalesRep> repositoryRows = [new RevenueBySalesRep(9, 456m, "Rep")];

        _cache
            .Setup(x => x.GetAsync<IReadOnlyList<RevenueBySalesRep>>(key, CancellationToken.None))
            .ReturnsAsync((IReadOnlyList<RevenueBySalesRep>?)null);
        _analyticsRepository
            .Setup(x => x.GetRevenueBySalesRep(startDate, endDate, CancellationToken.None, 9, 3))
            .ReturnsAsync(repositoryRows);

        var handler = new GetRevenueBySalesRepHandler(
            new Mock<ILogger<GetRevenueBySalesRepHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        var result = await handler.Handle(
            new GetRevenueBySalesRepQuery(startDate, endDate, 9, 3),
            CancellationToken.None
        );

        Assert.That(result.Single().Revenue, Is.EqualTo(456m));
        _analyticsRepository.Verify(
            x => x.GetRevenueBySalesRep(startDate, endDate, CancellationToken.None, 9, 3),
            Times.Once
        );
        VerifyCacheSet(
            key,
            (IReadOnlyList<RevenueBySalesRep> rows) => rows.Single().Revenue == 456m,
            TimeSpan.FromHours(1)
        );
    }

    [Test]
    public async Task ProductMutations_InvalidateProductsCollectionPrefix()
    {
        _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
        _productRepository
            .Setup(x => x.Create(It.IsAny<Product>(), CancellationToken.None))
            .ReturnsAsync(1);
        _productRepository
            .Setup(x => x.Update(It.IsAny<Product>(), CancellationToken.None))
            .ReturnsAsync(1);
        _productRepository
            .Setup(x => x.GetById(1, CancellationToken.None))
            .ReturnsAsync(
                new Product
                {
                    Id = 1,
                    Name = "B",
                    Price = 11m,
                }
            );
        _employeeRepository
            .Setup(x => x.CountAssignedToProduct(1, CancellationToken.None))
            .ReturnsAsync(0);
        _productRepository.Setup(x => x.SoftDelete(1, CancellationToken.None)).ReturnsAsync(1);

        var createHandler = new CreateProductHandler(
            new Mock<ILogger<CreateProductHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );
        var updateHandler = new UpdateProductHandler(
            new Mock<ILogger<UpdateProductHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );
        var deleteHandler = new SoftDeleteProductHandler(
            new Mock<ILogger<SoftDeleteProductHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        await createHandler.Handle(
            new CreateProductCommand("A", null, 10m),
            CancellationToken.None
        );
        await updateHandler.Handle(
            new UpdateProductCommand(1, "B", null, 11m),
            CancellationToken.None
        );
        await deleteHandler.Handle(new SoftDeleteProductCommand(1), CancellationToken.None);

        _cache.Verify(
            x => x.RemoveByPrefixAsync(CacheKeys.Products.GetAll(), CancellationToken.None),
            Times.Exactly(3)
        );
    }

    [Test]
    public async Task NoCallListMutations_InvalidateNoCallListPrefix()
    {
        _currentUser.SetupGet(x => x.EmployeeId).Returns(2);
        _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
        _noCallListRepository
            .Setup(x => x.AddContactEntry(5, "Threat", 2, CancellationToken.None))
            .ReturnsAsync(10);
        _noCallListRepository
            .Setup(x => x.AddCompanyEntry(7, "Legal", 2, CancellationToken.None))
            .ReturnsAsync(11);

        var addHandler = new AddNoCallListEntryHandler(
            new Mock<ILogger<AddNoCallListEntryHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );
        var removeHandler = new HardDeleteNoCallListEntryHandler(
            new Mock<ILogger<HardDeleteNoCallListEntryHandler>>().Object,
            _repository.Object,
            _currentUser.Object,
            _cache.Object
        );

        await addHandler.Handle(
            new AddNoCallListEntryCommand(5, null, "Threat"),
            CancellationToken.None
        );
        await addHandler.Handle(
            new AddNoCallListEntryCommand(null, 7, "Legal"),
            CancellationToken.None
        );
        await removeHandler.Handle(
            new HardDeleteNoCallListEntryCommand(10),
            CancellationToken.None
        );

        _cache.Verify(
            x => x.RemoveByPrefixAsync(CacheKeys.NoCallList, CancellationToken.None),
            Times.Exactly(3)
        );
    }

    [Test]
    public async Task EmployeeMutations_InvalidateRelevantEmployeePrefixes()
    {
        _currentUser.SetupGet(x => x.Role).Returns(EmployeeRole.Admin);
        _employeeRepository
            .Setup(x => x.Create(It.IsAny<Employee>(), CancellationToken.None))
            .ReturnsAsync(1);
        _employeeRepository
            .SetupSequence(x => x.GetById(It.IsAny<long>(), CancellationToken.None))
            .ReturnsAsync(new Employee { Id = 10, Role = EmployeeRole.SalesManager })
            .ReturnsAsync(
                new Employee
                {
                    Id = 20,
                    Role = EmployeeRole.SalesRep,
                    ManagerId = 7,
                }
            )
            .ReturnsAsync(
                new Employee
                {
                    Id = 20,
                    Role = EmployeeRole.SalesRep,
                    ManagerId = 10,
                }
            );
        _employeeRepository
            .Setup(x => x.AssignManager(20, 10, CancellationToken.None))
            .ReturnsAsync(1);
        _employeeRepository
            .Setup(x => x.AssignProduct(20, 3, CancellationToken.None))
            .ReturnsAsync(1);
        _productRepository
            .Setup(x => x.GetById(3, CancellationToken.None))
            .ReturnsAsync(
                new Product
                {
                    Id = 3,
                    Name = "Product",
                    Price = 10m,
                }
            );

        var createHandler = new CreateEmployeeHandler(
            new Mock<ILogger<CreateEmployeeHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );
        var assignManagerHandler = new AssignManagerHandler(
            new Mock<ILogger<AssignManagerHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );
        var assignProductHandler = new AssignProductHandler(
            new Mock<ILogger<AssignProductHandler>>().Object,
            _currentUser.Object,
            _repository.Object,
            _cache.Object
        );

        await createHandler.Handle(
            new CreateEmployeeCommand(
                "Rep",
                "rep@test.com",
                "password",
                EmployeeRole.SalesRep,
                ManagerId: 10
            ),
            CancellationToken.None
        );
        await assignManagerHandler.Handle(new AssignManagerCommand(20, 10), CancellationToken.None);
        await assignProductHandler.Handle(new AssignProductCommand(20, 3), CancellationToken.None);

        _cache.Verify(
            x => x.RemoveByPrefixAsync(CacheKeys.Employees.GetAll(), CancellationToken.None),
            Times.Exactly(3)
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Employees.GetAllManagedBy(7),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Employees.GetAllManagedBy(10),
                    CancellationToken.None
                ),
            Times.Exactly(3)
        );
    }

    [Test]
    public async Task InvalidateCachedRevenueCollections_RemovesAllRevenuePrefixes()
    {
        var order = new Order { SalesRepId = 20, OverseenByManagerId = 10 };

        await HandlerHelpers.InvalidateCachedRevenueCollections(
            _cache.Object,
            order,
            CancellationToken.None
        );

        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueByCompanyPrefix(),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueByIndustryPrefix(),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueBySalesRepPrefix(),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueBySalesManagerPrefix(null),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueBySalesRepPrefix(20),
                    CancellationToken.None
                ),
            Times.Once
        );
        _cache.Verify(
            x =>
                x.RemoveByPrefixAsync(
                    CacheKeys.Analytics.RevenueBySalesManagerPrefix(10),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    private void VerifyCacheSet<T>(string key, Func<T, bool> valueMatches, TimeSpan minimumTtl)
    {
        _cache.Verify(
            x =>
                x.SetAsync(
                    key,
                    It.Is<T>(value => valueMatches(value)),
                    It.Is<TimeSpan?>(ttl =>
                        ttl >= minimumTtl && ttl < minimumTtl.Add(TimeSpan.FromSeconds(1))
                    ),
                    CancellationToken.None
                ),
            Times.Once
        );
    }

    private void VerifyCacheSetNever<T>()
    {
        _cache.Verify(
            x =>
                x.SetAsync(
                    It.IsAny<string>(),
                    It.IsAny<T>(),
                    It.IsAny<TimeSpan?>(),
                    CancellationToken.None
                ),
            Times.Never
        );
    }
}
