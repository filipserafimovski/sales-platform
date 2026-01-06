using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class UpdateContactHandler(IContactRepository repo)
    {
        private readonly IContactRepository _repo = repo;

        public async Task Handle(UpdateContactCommand command)
        {
            var contact = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Contact not found");

            contact.CompanyId = command.CompanyId;
            contact.Name = command.Name;
            contact.Email = command.Email;
            contact.Phone = command.Phone;

            await _repo.Update(contact);
        }
    }
}