using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class UpdateCompanyHandler(
        ILogger<UpdateCompanyHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<UpdateCompanyCommand>
    {
        public async Task Handle(UpdateCompanyCommand command, CancellationToken cancellationToken)
        {
            CompanyGuards.EnsureCanUpdate(currentUser);

            CompanyValidator.Validate(command.Name);

            var normalizedCustomIndustryName = CompanyIndustryHelpers.NormalizeCustomIndustryName(
                command.Industry,
                command.CustomIndustryName
            );

            var existing = await repository.Companies.GetByNameAndIndustry(
                command.Name,
                command.Industry,
                normalizedCustomIndustryName,
                cancellationToken
            );
            if (existing != null && existing.Id != command.Id)
            {
                throw new BusinessRuleException(
                    $"Company '{command.Name}' already exists in industry '{CompanyIndustryHelpers.FormatIndustry(command.Industry, normalizedCustomIndustryName)}'"
                );
            }

            var affectedRows = await repository.Companies.Update(
                new Domain.Entities.Company()
                {
                    Id = command.Id,
                    Name = command.Name,
                    CustomIndustryName = normalizedCustomIndustryName,
                    Industry = command.Industry,
                },
                cancellationToken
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
