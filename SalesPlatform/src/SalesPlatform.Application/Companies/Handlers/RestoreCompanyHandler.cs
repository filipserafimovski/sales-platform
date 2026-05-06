using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class RestoreCompanyHandler(
        ILogger<RestoreCompanyHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<RestoreCompanyCommand>
    {
        public async Task Handle(RestoreCompanyCommand command, CancellationToken cancellationToken)
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Companies.Restore(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Deleted company with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Company {CompanyId} restored by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
