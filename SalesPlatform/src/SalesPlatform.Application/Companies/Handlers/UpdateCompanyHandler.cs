using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Application.Repositories;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class UpdateCompanyHandler(
        ILogger<UpdateCompanyHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : ICommandHandler<UpdateCompanyCommand>
    {
        public async Task Handle(UpdateCompanyCommand command)
        {
            CompanyGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.Update(
                new Domain.Entities.Company()
                {
                    Id = command.Id,
                    Name = command.Name,
                    Industry = command.Industry,
                }
            );

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Company with Id = {command.Id} not found");
            }

            logger.LogInformation(
                "Company {CompanyId} updated by employee {EmployeeId}",
                command.Id,
                currentUser.EmployeeId
            );
        }
    }
}
