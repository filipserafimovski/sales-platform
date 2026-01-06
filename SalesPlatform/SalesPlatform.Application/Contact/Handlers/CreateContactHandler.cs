using SalesPlatform.Domain.Repositories;
using Entities = SalesPlatform.Domain.Entities;
using SalesPlatform.Application.Contact.Commands;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class CreateContactHandler(IContactRepository repo)
    {
        private readonly IContactRepository _repo = repo;

        public async Task<long> Handle(CreateContactCommand command)
        {
            var contact = new Entities.Contact
            {
                CompanyId = command.CompanyId,
                Name = command.Name,
                Email = command.Email,
                Phone = command.Phone,
                CreatedAt = DateTime.UtcNow
            };

            return await _repo.Create(contact);
        }
    }
}
