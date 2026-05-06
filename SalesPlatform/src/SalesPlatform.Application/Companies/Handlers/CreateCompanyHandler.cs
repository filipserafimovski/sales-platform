using Microsoft.Extensions.Logging;
using SalesPlatform.Application.Abstractions.Auth;
using SalesPlatform.Application.Abstractions.CQRS;
using SalesPlatform.Application.Abstractions.Repositories;
using SalesPlatform.Application.Common;
using SalesPlatform.Application.Companies.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Entities;
using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Application.Companies.Handlers
{
    public class CreateCompanyHandler(
        ILogger<CreateCompanyHandler> logger,
        ICurrentUser currentUser,
        IRepository repository
    ) : ICommandHandler<CreateCompanyCommand, long>
    {
        public async Task<long> Handle(
            CreateCompanyCommand command,
            CancellationToken cancellationToken
        )
        {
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
            if (existing != null)
            {
                throw new InvalidOperationException(
                    $"Company '{command.Name}' already exists in industry '{CompanyIndustryHelpers.FormatIndustry(command.Industry, normalizedCustomIndustryName)}'"
                );
            }

            var softDeletedExists = await repository.Companies.ExistsSoftDeletedByNameAndIndustry(
                command.Name,
                command.Industry,
                normalizedCustomIndustryName,
                cancellationToken
            );
            if (softDeletedExists)
            {
                throw new SoftDeletedCompanyExistsException();
            }

            CompanyValidator.Validate(command.Name);

            var company = new Company
            {
                Name = command.Name,
                CustomIndustryName = normalizedCustomIndustryName,
                Industry = command.Industry,
                CreatedAt = DateTime.UtcNow,
            };

            logger.LogInformation(
                "Company {CompanyName} created by employee {EmployeeId}",
                command.Name,
                currentUser.EmployeeId
            );

            return await repository.Companies.Create(company, cancellationToken);
        }
    }
}
