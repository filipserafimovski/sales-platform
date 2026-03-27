using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class DeleteCompanyHandler(
        ILogger<DeleteCompanyHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<DeleteCompanyCommand>
    {
        public async Task Handle(DeleteCompanyCommand command, CancellationToken cancellationToken)
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repository.Companies.Delete(command.Id, cancellationToken);
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Company with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Company {CompanyId} deleted by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
