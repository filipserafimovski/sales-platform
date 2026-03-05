using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Validation;
using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Company.Commands;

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
                CreatedAt = DateTime.UtcNow
            };

            return await repo.Create(company);
        }
    }
}
