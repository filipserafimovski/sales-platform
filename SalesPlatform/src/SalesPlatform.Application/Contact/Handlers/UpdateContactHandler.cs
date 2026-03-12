using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Contact.Commands;
using SalesPlatform.Application.Exceptions;
using SalesPlatform.Domain.Repositories;

namespace SalesPlatform.Application.Contact.Handlers
{
    public class UpdateContactHandler(ICurrentUser currentUser, IContactRepository repo)
        : ICommandHandler<UpdateContactCommand>
    {
        public async Task Handle(UpdateContactCommand command)
        {
            ContactGuards.EnsureCanUpdate(currentUser);

            var affectedRows = await repo.Update(
                new Domain.Entities.Contact
                {
                    Id = command.Id,
                    Name = command.Name,
                    Email = command.Email,
                    Phone = command.Phone,
                    LastContactedOn = command.LastContactedOn,
                }
            );

            if (affectedRows <= 0)
            {
                throw new NotFoundException($"Contact with Id = {command.Id} not found");
            }
        }
    }
}
