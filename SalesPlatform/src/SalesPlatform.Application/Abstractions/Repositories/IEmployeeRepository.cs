using SalesPlatform.Application.Common.Pagination;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Abstractions.Repositories
{
    public interface IEmployeeRepository
    {
        Task<long> Create(Employee employee, CancellationToken cancellationToken);

        Task<Employee?> GetById(long id, CancellationToken cancellationToken);

        Task<EmployeeDto?> GetDtoById(long id, CancellationToken cancellationToken);

        Task<Employee?> GetByEmailWithPassword(string email, CancellationToken cancellationToken);

        Task<PagedResult<EmployeeDto>> GetAll(
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? search = null
        );

        Task<int> Update(Employee employee, CancellationToken cancellationToken);

        Task<int> Deactivate(long id, CancellationToken cancellationToken);

        Task<PagedResult<EmployeeDto>> GetByManagerId(
            long managerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken,
            string? search = null
        );

        Task<bool> IsManagedBy(
            long salesRepId,
            long managerId,
            CancellationToken cancellationToken
        );

        Task<IReadOnlyList<long>> GetManagedSalesRepIds(
            long managerId,
            CancellationToken cancellationToken
        );

        Task<int> AssignManager(
            long salesRepId,
            long managerId,
            CancellationToken cancellationToken
        );

        Task<int> AssignProduct(
            long salesRepId,
            long productId,
            CancellationToken cancellationToken
        );

        Task<int> CountAssignedToProduct(long productId, CancellationToken cancellationToken);

        Task<int> ReassignManager(
            long fromManagerId,
            long toManagerId,
            CancellationToken cancellationToken
        );

        Task<Employee?> GetByEmail(string email, CancellationToken cancellationToken);
    }
}
