using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record HardDeleteContactCommand(long Id) : ICommand;
}
