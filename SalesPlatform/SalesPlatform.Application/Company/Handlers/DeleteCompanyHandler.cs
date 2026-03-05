using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Company.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Company.Handlers
{
    public class DeleteCompanyHandler(ICurrentUser currentUser, ICompanyRepository repo)
        : ICommandHandler<DeleteCompanyCommand>
    {
        public async Task Handle(DeleteCompanyCommand command)
        {
            CompanyGuards.EnsureCanDelete(currentUser);
            
            var affectedRows = await repo.Delete(command.Id);
            
            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Company with Id = {command.Id} not found");
            }
        }
    }
}
