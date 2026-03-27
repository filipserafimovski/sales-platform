using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public class GetEmployeeByIdHandler(
        ILogger<GetEmployeeByIdHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetEmployeeByIdQuery, EmployeeDto>
    {
        public async Task<EmployeeDto> Handle(
            GetEmployeeByIdQuery query,
            CancellationToken cancellationToken
        )
        {
            var employee =
                await repository.Employees.GetById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {query.Id} not found");

            EmployeeGuards.EnsureCanRead(currentUser, employee);

            logger.LogInformation(
                "Employee {TargetEmployeeId} fetched by {EmployeeId}",
                query.Id,
                currentUser.EmployeeId
            );

            return await repository.Employees.GetDtoById(query.Id, cancellationToken)
                ?? throw new NotFoundException($"Employee with Id = {query.Id} not found");
        }
    }
}
