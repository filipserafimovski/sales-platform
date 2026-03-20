using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class DeleteCompanyHandler(
        ILogger<DeleteCompanyHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : ICommandHandler<DeleteCompanyCommand>
    {
        public async Task Handle(DeleteCompanyCommand command, CancellationToken cancellationToken)
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            var affectedRows = await repo.Delete(command.Id, cancellationToken);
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
