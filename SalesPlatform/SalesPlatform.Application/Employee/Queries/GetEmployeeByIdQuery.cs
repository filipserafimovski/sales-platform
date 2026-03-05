using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Employee.Queries
{
    public record GetEmployeeByIdQuery(long Id)
        : IQuery<Domain.Entities.Employee?>;
}
