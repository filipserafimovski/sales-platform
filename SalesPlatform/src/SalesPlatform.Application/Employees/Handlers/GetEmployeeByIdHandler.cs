using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetEmployeeByIdHandler(
        ILogger<GetEmployeeByIdHandler> logger,
        ICurrentUser currentUser,
        IEmployeeRepository repo
    ) : IQueryHandler<GetEmployeeByIdQuery, EmployeeDto>
    {
        public async Task<EmployeeDto> Handle(
            GetEmployeeByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var employee =
                await repo.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {query.Id} not found");

            EmployeeGuards.EnsureCanRead(currentUser, employee);

            logger.LogInformation(
                "Employee {TargetEmployeeId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repo.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {query.Id} not found");
        }
    }
}
