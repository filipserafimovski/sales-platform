using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employees.Queries
{
    public record GetEmployeeByIdQuery(long Id) : IQuery<Domain.Entities.Employee>;
}
