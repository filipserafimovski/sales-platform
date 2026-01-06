using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Company.Handlers
{
    public class UpdateCompanyHandler(ICompanyRepository repo)
    {
        private readonly ICompanyRepository _repo = repo;

        public async Task Handle(UpdateCompanyCommand command)
        {
            var company = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Company not found");

            company.Name = command.Name;
            company.Industry = command.Industry;

            await _repo.Update(company);
        }
    }
}
