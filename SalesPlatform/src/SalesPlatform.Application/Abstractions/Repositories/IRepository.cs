namespace SalesPlatform.Application.Abstractions.Repositories;

public interface IRepository
{
    IAnalyticsRepository Analytics { get; }

    ICompanyRepository Companies { get; }

    IContactRepository Contacts { get; }

    IEmployeeRepository Employees { get; }

    IFollowUpRepository FollowUps { get; }

    ILeadRepository Leads { get; }

    INoCallListRepository NoCallList { get; }

    IOrderItemRepository OrderItems { get; }

    IOrderRepository Orders { get; }

    IProductRepository Products { get; }
}
