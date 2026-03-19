using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record DeleteContactCommand(long Id) : ICommand;
}
