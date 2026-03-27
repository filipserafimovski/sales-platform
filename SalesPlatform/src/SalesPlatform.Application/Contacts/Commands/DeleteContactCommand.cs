using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record DeleteContactCommand(long Id) : ICommand;
}
