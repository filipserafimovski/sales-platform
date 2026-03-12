using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contact.Commands
{
    public record DeleteContactCommand(long Id) : ICommand;
}
