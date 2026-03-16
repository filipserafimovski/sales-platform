using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Company.Handlers
{
    public class CreateCompanyHandler(
        ILogger<CreateCompanyHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : ICommandHandler<CreateCompanyCommand, long>
    {
        public async Task<long> Handle(CreateCompanyCommand command)
        {
            CompanyValidator.Validate(command.Name);

            var company = new Entities.Company
            {
                Name = command.Name,
                Industry = command.Industry,
                CreatedAt = DateTime.UtcNow,
            };

            logger.LogInformation(
                "Company {CompanyName} created by employee {EmployeeId}",
                command.Name,
                currentUser.EmployeeId
            );

            return await repo.Create(company);
        }
    }
}
