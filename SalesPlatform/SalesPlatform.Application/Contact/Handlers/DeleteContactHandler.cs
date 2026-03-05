using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class DeleteContactHandler(ICurrentUser currentUser, IContactRepository repo)
        : ICommandHandler<DeleteContactCommand>
    {
        public async Task Handle(DeleteContactCommand command)
        {
            ContactGuards.EnsureCanDelete(currentUser);

            var contact = await repo.GetById(command.Id)
                          ?? throw new InvalidOperationException("Contact not found");
            
            await repo.Delete(contact.Id);
        }
    }
}
