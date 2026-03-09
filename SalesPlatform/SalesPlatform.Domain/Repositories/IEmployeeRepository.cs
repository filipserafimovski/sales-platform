using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories
{
    public interface IEmployeeRepository
    {
        Task<long> Create(Employee employee);

        Task<Employee?> GetById(long id);
        
        Task<Employee?> GetByEmail(string email);

        Task<IReadOnlyList<Employee>> GetAll();

        Task<int> Update(Employee employee);

        Task<int> Deactivate(long id);

        Task<IReadOnlyList<Employee>> GetByManagerId(long managerId);

        Task<bool> IsManagedBy(long salesRepId, long managerId);

        Task<IReadOnlyList<long>> GetManagedSalesRepIds(long managerId);

        Task<int> AssignManager(long salesRepId, long managerId);
        
        Task<int> AssignProduct(long salesRepId, long productId);
        
    }
}
