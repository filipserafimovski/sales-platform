using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Company.Handlers
{
    public class DeleteCompanyHandler(ICompanyRepository repo)
    {
        private readonly ICompanyRepository _repo = repo;

        public async Task Handle(DeleteCompanyCommand command)
        {
            var company = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Company not found");
            await _repo.Delete(company.Id);
        }
    }
}
