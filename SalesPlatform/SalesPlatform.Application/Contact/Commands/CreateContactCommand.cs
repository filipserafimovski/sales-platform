namespace SalesPlatform.Application.Contact.Commands
{
    public record CreateContactCommand(
        long CompanyId,
        string Name,
        string Email,
        string? Phone
    );
}
