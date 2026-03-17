using SalesPlatform.Application.Abstractions;
using SalesPlatform.Domain.Enums;

namespace SalesPlatform.Application.Contacts.Commands
{
    public record CreateContactCommand(
        string CompanyName,
        CompanyIndustry CompanyIndustry,
        string Name,
        string Email,
        string? Phone
    ) : ICommand<long>;
}
