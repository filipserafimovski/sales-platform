using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class DeleteContactHandler(ICurrentUser currentUser, IContactRepository repo)
        : ICommandHandler<DeleteContactCommand>
    {
        public async Task Handle(DeleteContactCommand command)
        {
            ContactGuards.EnsureCanDelete(currentUser);
            
            var affectedRows = await repo.Delete(command.Id);

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Contact with Id = {command.Id} not found");
            }
        }
    }
}
