using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class DeleteContactHandler(IContactRepository repo)
    {
        private readonly IContactRepository _repo = repo;

        public async Task Handle(DeleteContactCommand command)
        {
            var contact = await _repo.GetById(command.Id) ?? throw new InvalidOperationException("Contact not found");
            await _repo.Delete(contact.Id);
        }
    }
}
