using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class UpdateContactHandler(ICurrentUser currentUser, IContactRepository repo)
        : ICommandHandler<UpdateContactCommand>
    {
        public async Task Handle(UpdateContactCommand command)
        {
            ContactGuards.EnsureCanUpdate(currentUser);

            var contact = await repo.GetById(command.Id)
                          ?? throw new NotFoundException($"Contact with Id = {command.Id} not found");

            contact.CompanyId = command.CompanyId;
            contact.Name = command.Name;
            contact.Email = command.Email;
            contact.Phone = command.Phone;

            await repo.Update(contact);
        }
    }
}