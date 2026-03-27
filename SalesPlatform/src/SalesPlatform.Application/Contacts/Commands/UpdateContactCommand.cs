using SalesPlatform.Application.Abstractions.CQRS;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record UpdateContactCommand(
        long Id,
        string Name,
        string Email,
        string? Phone,
        DateTime? LastContactedOn
    ) : ICommand;
}
