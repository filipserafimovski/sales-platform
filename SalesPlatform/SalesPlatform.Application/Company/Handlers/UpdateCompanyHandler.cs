using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;

namespace SalesPlatform.Application.Company.Handlers
{
    public class UpdateCompanyHandler(ICurrentUser currentUser, ICompanyRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ICompanyRepository _repo = repo;

        public async Task Handle(UpdateCompanyCommand command)
        {
            CompanyGuards.EnsureCanUpdate(_currentUser);

            var company = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Company not found");

            company.Name = command.Name;
            company.Industry = command.Industry;

            await _repo.Update(company);
        }
    }
}
