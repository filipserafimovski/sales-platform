using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetAllEmployeesQuery() : IQuery<IReadOnlyList<Domain.Entities.Employee>>;
}
