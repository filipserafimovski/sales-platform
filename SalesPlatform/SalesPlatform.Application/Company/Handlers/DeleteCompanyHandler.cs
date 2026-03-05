using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;

namespace SalesPlatform.Application.Company.Handlers
{
    public class DeleteCompanyHandler(ICurrentUser currentUser, ICompanyRepository repo)
        : ICommandHandler<DeleteCompanyCommand>
    {
        public async Task Handle(DeleteCompanyCommand command)
        {
            CompanyGuards.EnsureCanDelete(currentUser);

            var company = await repo.GetById(command.Id)
                          ?? throw new InvalidOperationException("Company not found");
            
            await repo.Delete(company.Id);
        }
    }
}
