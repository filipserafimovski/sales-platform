using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Domain.Repositories
{
    public interface IEmployeeRepository
    {
        Task<long> Create(Employee employee);

        Task<Employee?> GetById(long id);

        Task<IReadOnlyList<Employee>> GetAll();

        Task Update(Employee employee);

        Task Delete(long id);

        Task<IReadOnlyList<Employee>> GetByManagerId(long managerId);
    }
}
