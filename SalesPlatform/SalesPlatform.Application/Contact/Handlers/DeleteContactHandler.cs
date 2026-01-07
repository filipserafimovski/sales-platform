using SalesPlatform.Domain.Repositories;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class DeleteContactHandler(ICurrentUser currentUser, IContactRepository repo)
    {
        private readonly ICurrentUser _currentUser = currentUser;
        private readonly IContactRepository _repo = repo;

        public async Task Handle(DeleteContactCommand command)
        {
            ContactGuards.EnsureCanDelete(_currentUser);

            var contact = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Contact not found");
            await _repo.Delete(contact.Id);
        }
    }
}
