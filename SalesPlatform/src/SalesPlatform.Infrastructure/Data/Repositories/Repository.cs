using SalesPlatform.Application.Abstractions.Repositories;

namespace SalesPlatform.Infrastructure.Data.Repositories;

public class Repository(IUnitOfWork unitOfWork, IDbConnectionFactory dbConnectionFactory)
    : IRepository
{
    public IAnalyticsRepository Analytics => new AnalyticsRepository(dbConnectionFactory);

    public ICompanyRepository Companies => new CompanyRepository(unitOfWork);

    public IContactRepository Contacts => new ContactRepository(unitOfWork);

    public IEmployeeRepository Employees => new EmployeeRepository(unitOfWork);

    public IFollowUpRepository FollowUps => new FollowUpRepository(unitOfWork);

    public ILeadRepository Leads => new LeadRepository(unitOfWork);

    public INoCallListRepository NoCallList => new NoCallListRepository(unitOfWork);

    public IOrderItemRepository OrderItems => new OrderItemRepository(unitOfWork);

    public IOrderRepository Orders => new OrderRepository(unitOfWork);

    public IProductRepository Products => new ProductRepository(unitOfWork);
}
