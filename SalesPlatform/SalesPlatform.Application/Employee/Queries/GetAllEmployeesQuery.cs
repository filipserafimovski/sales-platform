using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Queries
{
    public record GetAllEmployeesQuery() 
        : IQuery<IReadOnlyList<Domain.Entities.Employee>>;
}
