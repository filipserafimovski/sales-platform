using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Repositories
{
    public interface IEmployeeRepository
    {
        Task<long> Create(Employee employee);

        Task<Employee?> GetById(long id);

        Task<EmployeeDto?> GetDtoById(long id);

        Task<Employee?> GetByEmail(string email);

        Task<IReadOnlyList<EmployeeDto>> GetAll();

        Task<int> Update(Employee employee);

        Task<int> Deactivate(long id);

        Task<IReadOnlyList<EmployeeDto>> GetByManagerId(long managerId);

        Task<bool> IsManagedBy(long salesRepId, long managerId);

        Task<IReadOnlyList<long>> GetManagedSalesRepIds(long managerId);

        Task<int> AssignManager(long salesRepId, long managerId);

        Task<int> AssignProduct(long salesRepId, long productId);

        Task<int> ReassignManager(long fromManagerId, long toManagerId);
    }
}
