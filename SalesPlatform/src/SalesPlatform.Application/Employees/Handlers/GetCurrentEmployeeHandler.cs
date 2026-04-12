using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Employees.DTOs;
using SalesPlatform.Application.Employees.Queries;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Employees.Handlers
{
    public sealed class GetCurrentEmployeeHandler(
        ILogger<GetCurrentEmployeeHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : IQueryHandler<GetCurrentEmployeeQuery, EmployeeDto>
    {
        public async Task<EmployeeDto> Handle(
            GetCurrentEmployeeQuery query,
            CancellationToken cancellationToken
        )
        {
            logger.LogInformation(
                "Employee {EmployeeId} fetched their own profile",
                currentUser.EmployeeId
            );

            return await repository.Employees.GetDtoById(currentUser.EmployeeId, cancellationToken)
                ?? throw new NotFoundException(
                    $"Employee with Id = {currentUser.EmployeeId} not found"
                );
        }
    }
}
