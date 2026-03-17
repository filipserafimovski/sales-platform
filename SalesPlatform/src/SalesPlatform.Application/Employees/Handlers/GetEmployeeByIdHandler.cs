using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetEmployeeByIdHandler(
        ILogger<GetEmployeeByIdHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetEmployeeByIdQuery, Employee>
    {
        public async Task<Employee> Handle(GetEmployeeByIdQuery query)
        {
            var employee =
                await repo.GetById(query.Id)
                ?? throw new NotFoundException($"Employee with Id = {query.Id} not found");

            EmployeeGuards.EnsureCanRead(currentUser, employee);

            logger.LogInformation(
                "Employee {TargetEmployeeId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return employee;
        }
    }
}
