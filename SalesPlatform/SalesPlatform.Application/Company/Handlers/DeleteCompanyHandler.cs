using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;

namespace SalesPlatform.Application.Company.Handlers
{
    public class DeleteCompanyHandler(ICurrentUser currentUser, ICompanyRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly ICompanyRepository _repo = repo;

        public async Task Handle(DeleteCompanyCommand command)
        {
            CompanyGuards.EnsureCanDelete(_currentUser);

            var company = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Company not found");
            await _repo.Delete(company.Id);
        }
    }
}
