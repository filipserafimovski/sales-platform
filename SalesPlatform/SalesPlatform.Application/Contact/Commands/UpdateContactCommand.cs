using SalesPlatform.Application.Abstractions;

namespace SalesPlatform.Application.Contact.Commands
{
    public record UpdateContactCommand(
        long Id,
        long CompanyId,
        string Name,
        string Email,
        string? Phone
    ) : ICommand;
}
