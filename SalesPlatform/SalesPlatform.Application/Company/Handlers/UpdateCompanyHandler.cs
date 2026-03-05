using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Company.Handlers
{
    public class UpdateCompanyHandler(ICurrentUser currentUser, ICompanyRepository repo)
        : ICommandHandler<UpdateCompanyCommand>
    {
        public async Task Handle(UpdateCompanyCommand command)
        {
            CompanyGuards.EnsureCanUpdate(currentUser);

            var company = await repo.GetById(command.Id)
                          ?? throw new NotFoundException($"Company with Id = {command.Id} not found");

            company.Name = command.Name;
            company.Industry = command.Industry;

            await repo.Update(company);
        }
    }
}
