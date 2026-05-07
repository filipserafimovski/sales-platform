using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record SoftDeleteContactCommand(long Id) : ICommand;
}
