using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Repositories;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class CreateCompanyHandler(
        ILogger<CreateCompanyHandler> logger,
        ICurrentUser currentUser,
        ICompanyRepository repo
    ) : ICommandHandler<CreateCompanyCommand, long>
    {
        public async Task<long> Handle(
            CreateCompanyCommand command,
            CancellationToken cancellationToken
        )
        {
            var existing = await repo.GetByNameAndIndustry(
                command.Name,
                command.Industry,
                cancellationToken
            );
            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"Company '{command.Name}' already exists in industry '{command.Industry}'"
                );
            }

            CompanyValidator.Validate(command.Name);

            var company = new Company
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

            return await repo.Create(company, cancellationToken);
        }
    }
}
