using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Domain.Repositories;
using SalesPlatform.Domain.Validation;
using Entities = SalesPlatform.Domain.Entities;

namespace SalesPlatform.Application.Company.Handlers
{
    public class CreateCompanyHandler(ICompanyRepository repo)
        : ICommandHandler<CreateCompanyCommand, long>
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

            return await repo.Create(company);
        }
    }
}
