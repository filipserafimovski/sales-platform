using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employee.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Employee.Handlers
{
    public class GetEmployeeByIdHandler(
        ILogger<GetEmployeeByIdHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetEmployeeByIdQuery, Entities.Employee>
    {
        public async Task<Entities.Employee> Handle(GetEmployeeByIdQuery query)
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
