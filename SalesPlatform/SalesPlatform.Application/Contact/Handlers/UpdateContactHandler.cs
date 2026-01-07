using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class UpdateContactHandler(ICurrentUser currentUser, IContactRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IContactRepository _repo = repo;

        public async Task Handle(UpdateContactCommand command)
        {
            ContactGuards.EnsureCanUpdate(_currentUser);

            var contact = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Contact not found");

            contact.CompanyId = command.CompanyId;
            contact.Name = command.Name;
            contact.Email = command.Email;
            contact.Phone = command.Phone;

            await _repo.Update(contact);
        }
    }
}